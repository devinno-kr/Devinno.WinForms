using Devinno.WinForms.Datas;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;
using SkiaSharp;

namespace Devinno.WinForms.Controls
{
    // 그리기(shadcn 구성 + v2 면 위계): 바탕 → 행(면·셀·선) → 머리글(묶음·정렬·필터 칸) → 요약 → 고정 경계선.
    // 스크롤되는 열은 가로 스크롤만큼 옮겨 [고정 경계, 오른쪽] 으로 자르고, 고정 열(과 Selector)은 그 왼쪽에 그 위로 그린다
    public partial class DvDataGrid
    {
        private const string InputFill = "surface.ev3";   // 입력 역할 상자 색(셀·필터 칸 상자와 편집기 배경)
        private const int SpanLookback = 64;   // shortcut: 보이는 첫 행보다 64행 넘게 위에서 시작한 RowSpan 셀은 안 그림, 그런 합치기가 생기면 행별 최대 RowSpan 을 따로 관리

        #region Draw
        /// <inheritdoc/>
        protected override void OnDraw(SKCanvas canvas, DvTheme theme)
        {
            var back = Util.ToColor(BackgroundColor);
            if (back.Alpha > 0) canvas.DrawColor(back);

            var m = CurrentModel();
            var L = Arrange(m);
            if (Width <= 0 || Height <= 0) return;
            float s = DpiScale;
            InputBox.Draw(canvas, L.Box, boxColor, borderColor, borderWidth, theme.Corner, s);   // 테두리를 먼저 칠하고 안쪽을 잘라 그린다(모서리에 바탕이 새지 않게)
            var inner = L.Box; float bw = borderWidth * s;
            inner.Inflate(-bw, -bw);
            if (inner.Width <= 0 || inner.Height <= 0 || m.Columns.Count == 0) return;

            var cols = Ordered(m);
            var idx = cols.Select(c => m.Columns.IndexOf(c)).ToArray();
            int nFixed = cols.Count(c => c.Fixed);
            var t = Tops(m.View);
            bool real = ReferenceEquals(m.View, view);   // 디자이너 견본은 스크롤하지 않는다
            float vy = real ? MathF.Round(vs.Position) : 0, hx = real ? MathF.Round(hs.Position) : 0;
            bool pressed = vs.ContentDown || hs.ContentDown;
            var hot = real && !Busy ? (pressed && pressRow != null ? pressRow : hoverRow) : null;
            var g = new Ctx(canvas, theme, m, L, cols, idx, nFixed, hx, Math.Max(1, MathF.Round(s)), hot, hot != null && hot == pressRow && pressed);

            canvas.Save();
            using (var rr = new SKRoundRect(inner, Math.Max(0, theme.Corner * s - bw))) canvas.ClipRoundRect(rr, antialias: true);
            DrawRows(g, t, vy);
            DrawHeader(g);
            DrawSummary(g);
            if (real)   // 스크롤 칸: 넘칠 때만 그려진다
            {
                using var sp = new SKPaint { IsAntialias = true };
                var sub = Util.ToColor(scrollBarColor ?? "subtext"); var line = Util.ToColor(lineColor);
                vs.Draw(canvas, sp, line, sub, g.Line);
                hs.Draw(canvas, sp, line, sub, g.Line);
            }
            if (nFixed > 0 && hx > 0) Fill(canvas, new SKRect(L.FixedRight - g.Line, L.Header.Top, L.FixedRight, L.Summary.Bottom), lineColor);   // 고정 열 경계: 밑으로 열이 지나갈 때만(세로선 없는 표)
            canvas.Restore();
            if (real) PlaceEditor();   // 편집 중이면 글자 칸을 지금 자리·테마 색으로
        }

        // 한 번 그리는 동안 함께 쓰는 값. Cols = 표시 순서, Idx = 그 열의 Columns 위치, HS = 가로 스크롤(px), Line = 선 두께(px), Hot = 밝게 칠할 행(올림·누름)
        private sealed record Ctx(SKCanvas Canvas, DvTheme Theme, Model M, GridLayout L, List<DvDataGridColumn> Cols, int[] Idx, int NFixed, float HS, float Line, DvDataGridRow? Hot, bool HotDown);

        private void DrawRows(Ctx g, float[] t, float vy)
        {
            var (canvas, L, v) = (g.Canvas, g.L, g.M.View);
            if (v.Count == 0)
            {
                Util.DrawText(canvas, "데이터 없음", Family, FontPx, FontStyle, L.Rows, Util.ToColor("subtext"), ContentAlignment.MiddleCenter, false);
                return;
            }
            var (first, last) = VisibleRows(t, L.Rows, vy);
            int start = Math.Max(0, first - SpanLookback);   // 위로 올라간 행에서 시작한 합치기 셀도 보이는 부분이 있으면 그린다
            SKRect RowRect(int i, int span = 1) => new(L.Rows.Left, L.Rows.Top + RowTop(t, i) - vy, L.Rows.Right, L.Rows.Top + RowTop(t, i + Math.Min(span, v.Count - i)) - vy);   // i + span 은 넘칠 수 있다(RowSpan = int.MaxValue)

            canvas.Save();
            canvas.ClipRect(L.Rows);
            for (int i = first; i <= last; i++)
            {
                var r = v[i];
                r.Bounds = RowRect(i);
                var face = r.Selected ? selectedRowColor : i % 2 == 1 && alternateRowColor != null ? alternateRowColor : rowColor;
                if (r != g.Hot) Fill(canvas, r.Bounds, face);
                else   // 올림·누름: 행 면을 HotList 만큼 밝게(면이 없으면 표 바탕 기준)
                {
                    var c = Util.ToColor(face);
                    Fill(canvas, r.Bounds, Oklab.ShiftLightness(c.Alpha == 0 ? Util.ToColor(boxColor) : c, g.Theme.HotList(g.HotDown)));
                }
            }
            for (int pass = 0; pass < 2; pass++)   // 스크롤되는 열 → 고정 열
            {
                bool fix = pass == 1;
                canvas.Save();
                canvas.ClipRect(fix ? new SKRect(L.Rows.Left, L.Rows.Top, L.FixedRight, L.Rows.Bottom) : new SKRect(L.FixedRight, L.Rows.Top, L.Rows.Right, L.Rows.Bottom));
                for (int i = start; i <= last; i++)
                    for (int d = fix ? 0 : g.NFixed; d < (fix ? g.NFixed : g.Cols.Count); d++)
                    {
                        var row = v[i];
                        if (g.Idx[d] >= row.Cells.Count) continue;   // 연결 뒤에 넣은 열은 셀이 없다
                        var cell = row.Cells[g.Idx[d]];
                        if (!cell.Visible || (i < first && Math.Max(1, cell.RowSpan) <= first - i)) continue;   // 위 행에서 시작했으면 걸쳐 들어오는 것만
                        int cs = Math.Clamp(cell.ColSpan, 1, (fix ? g.NFixed : g.Cols.Count) - d);   // 합치기는 보이는 열·행 안으로
                        float x0 = ColX(g, d, false), x1 = ColX(g, d + cs - 1, true);
                        if (!fix && (x1 <= L.FixedRight || x0 >= L.Rows.Right)) continue;   // 가로로 안 보이는 열은 그리지 않는다
                        var rr = RowRect(i, Math.Max(1, cell.RowSpan));
                        DrawCell(g, cell, new SKRect(x0, rr.Top, x1, rr.Bottom));
                    }
                canvas.Restore();
            }
            if (L.SelectorWidth > 0)
                for (int i = first; i <= last; i++)
                    DrawSelector(g, new SKRect(L.Rows.Left, v[i].Bounds.Top, L.Rows.Left + L.SelectorWidth, v[i].Bounds.Bottom), v[i].Selected);
            for (int i = first; i <= Math.Min(last, v.Count - 2); i++)   // 마지막 행 아래는 없음
                Fill(canvas, new SKRect(L.Rows.Left, v[i].Bounds.Bottom - g.Line, L.Rows.Right, v[i].Bounds.Bottom), lineColor);
            canvas.Restore();
        }

        // 표시 순서 d 열의 왼쪽(right=false)/오른쪽 x, 스크롤되는 열은 가로 스크롤 반영
        private static float ColX(Ctx g, int d, bool right) { var b = g.Cols[d].Bounds; return (right ? b.Right : b.Left) - (d < g.NFixed ? 0 : g.HS); }

        private void DrawCell(Ctx g, DvDataGridCell cell, SKRect b)
        {
            var canvas = g.Canvas;
            cell.Bounds = b;
            Fill(canvas, b, cell.Row.Selected ? cell.SelectedCellBackColor : cell.CellBackColor);
            int sc = canvas.Save();
            canvas.ClipRect(b);
            if (!cell.Enabled)
            {
                using var fade = new SKPaint { Color = SKColors.Black.WithAlpha((byte)Math.Round(255 * g.Theme.DisabledOpacity)) };
                canvas.SaveLayer(fade);
            }
            cell.OnDraw(canvas, g.Theme, b);
            canvas.RestoreToCount(sc);
        }

        private void DrawSelector(Ctx g, SKRect b, bool on) =>
            DvCheckBox.DrawCheck(g.Canvas, g.Theme, MarkBox(b, SelectorBox), on, Util.ToColor("subtext"), Util.ToColor("primary"), Util.ToColor("white"), DpiScale);

        private void DrawHeader(Ctx g)
        {
            var (canvas, L) = (g.Canvas, g.L);
            float s = DpiScale, ch = Px(columnHeight);
            var colLine = columnLineColor ?? lineColor;
            canvas.Save();
            canvas.ClipRect(L.Header);
            Fill(canvas, L.Header, columnColor);
            for (int pass = 0; pass < 2; pass++)
            {
                bool fix = pass == 1;
                canvas.Save();
                canvas.ClipRect(fix ? new SKRect(L.Header.Left, L.Header.Top, L.FixedRight, L.Header.Bottom) : new SKRect(L.FixedRight, L.Header.Top, L.Rows.Right, L.Header.Bottom));
                float dx = fix ? 0 : -g.HS;
                foreach (var grp in g.M.Groups)
                {
                    if (grp.Bounds.IsEmpty || g.Cols.Where(c => c.Fixed == fix).All(c => !Ancestors(g.M, c).Contains(grp))) continue;
                    var b = grp.Bounds; b.Offset(dx, 0);
                    float pad = MathF.Round(CellPad * s);
                    DrawCellText(canvas, grp.HeaderText ?? grp.Name, new SKRect(b.Left + pad, b.Top, b.Right - pad, b.Bottom), Util.ToColor(grp.TextColor ?? columnTextColor), ContentAlignment.MiddleCenter, DvFontStyle.Bold);
                    Fill(canvas, new SKRect(b.Left + pad, b.Bottom - g.Line, b.Right - pad, b.Bottom), colLine);   // 묶음 아래 선(좌우 여백, 세로선 없음)
                }
                for (int d = fix ? 0 : g.NFixed; d < (fix ? g.NFixed : g.Cols.Count); d++)
                {
                    var c = g.Cols[d];
                    var b = c.Bounds; b.Offset(dx, 0);
                    DrawColumnHeader(c, canvas, b);
                    if (c.UseFilter)
                    {
                        var f = c.FilterBounds; f.Offset(dx, 0);
                        var fb = DrawInputBox(canvas, g.Theme, f, InputObject == c, false);
                        if (string.IsNullOrEmpty(c.FilterText) && InputObject != c)   // 빈 필터 칸은 돋보기(무엇을 넣는 칸인지)
                        {
                            float isz = FontPx * 0.8F, ip = MathF.Round(CellPad * DpiScale);
                            Util.DrawIcon(canvas, "fa-magnifying-glass", isz, new SKRect(fb.Left + ip, fb.Top, fb.Left + ip + isz, fb.Bottom), Util.ToColor("subtext"));
                        }
                        else DrawCellText(canvas, c.FilterText, TextRect(f), Util.ToColor(TextColor), ContentAlignment.MiddleLeft);
                    }
                }
                canvas.Restore();
            }
            if (L.SelectorWidth > 0)   // 머리글 체크 = 보이는 행 중 하나라도 고름
                DrawSelector(g, new SKRect(L.Header.Left, L.Header.Top, L.Header.Left + L.SelectorWidth, L.Header.Top + L.Levels * ch), g.M.View.Any(r => r.Selected));
            Fill(canvas, new SKRect(L.Header.Left, L.Header.Bottom - g.Line, L.Header.Right, L.Header.Bottom), colLine);
            canvas.Restore();
        }

        // 머리글 글자(Bold, 숫자 열은 오른쪽, 가운데 내용 열은 가운데) + 바로 오른쪽 정렬 아이콘(꺼짐 = 위아래 subtext, 켜짐 = 위/아래 글자색)
        private void DrawColumnHeader(DvDataGridColumn c, SKCanvas canvas, SKRect b)
        {
            float px = FontPx, pad = MathF.Round(CellPad * DpiScale);
            var rt = new SKRect(b.Left + pad, b.Top, b.Right - pad, b.Bottom);
            var color = Util.ToColor(c.TextColor ?? columnTextColor);
            bool sort = c.UseSort || c.SortState != DvDataGridColumnSortState.None;
            float isz = px * 0.8F, gap = px * 0.4F, iw = sort ? isz + gap : 0;
            var text = Ellipsis(c.HeaderText ?? c.Name, Family, px, DvFontStyle.Bold, rt.Width - iw);
            float tw = Util.MeasureText(text, Family, px, DvFontStyle.Bold).Width;
            float x = c switch
            {
                IDvDataGridNumberColumn => rt.Right - tw - iw,   // 머리글은 내용 정렬을 따른다
                DvDataGridLampColumn or DvDataGridCheckBoxColumn or DvDataGridImageColumn or DvDataGridButtonColumn or DvDataGridInputBoolColumn => MathF.Max(rt.Left, rt.MidX - (tw + iw) / 2F),
                _ => rt.Left,
            };
            canvas.Save();
            canvas.ClipRect(b);   // 좁은 열에서 옆 열로 넘치지 않게
            Util.DrawText(canvas, text, Family, px, DvFontStyle.Bold, new SKRect(x, b.Top, x + tw + 1, b.Bottom), color, ContentAlignment.MiddleLeft, false);
            if (sort)
            {
                var icon = c.SortState switch { DvDataGridColumnSortState.Asc => "fa-arrow-up", DvDataGridColumnSortState.Desc => "fa-arrow-down", _ => "fa-arrows-up-down" };
                float ix = x + tw + gap;
                Util.DrawIcon(canvas, icon, isz, new SKRect(ix, b.Top, ix + isz, b.Bottom), c.SortState == DvDataGridColumnSortState.None ? Util.ToColor("subtext") : color);
            }
            canvas.Restore();
        }

        private void DrawSummary(Ctx g)
        {
            var (canvas, L, m) = (g.Canvas, g.L, g.M);
            if (m.Summary.Count == 0) return;
            float rh = Px(rowHeight);
            canvas.Save();
            canvas.ClipRect(L.Summary);
            Fill(canvas, L.Summary, summaryRowColor);
            for (int k = 0; k < m.Summary.Count; k++) m.Summary[k].Bounds = new SKRect(L.Summary.Left, L.Summary.Top + k * rh, L.Summary.Right, L.Summary.Top + (k + 1) * rh);
            for (int pass = 0; pass < 2; pass++)
            {
                bool fix = pass == 1;
                canvas.Save();
                canvas.ClipRect(fix ? new SKRect(L.Summary.Left, L.Summary.Top, L.FixedRight, L.Summary.Bottom) : new SKRect(L.FixedRight, L.Summary.Top, L.Rows.Right, L.Summary.Bottom));
                for (int k = 0; k < m.Summary.Count; k++)
                    foreach (var cell in m.Summary[k].Cells)
                    {
                        int d = cell.ColumnIndex >= 0 && cell.ColumnIndex < m.Columns.Count ? g.Cols.IndexOf(m.Columns[cell.ColumnIndex]) : -1;
                        if (!cell.Visible || d < 0 || (d < g.NFixed) != fix) continue;
                        int cs = Math.Clamp(cell.ColSpan, 1, (fix ? g.NFixed : g.Cols.Count) - d), rs = Math.Clamp(cell.RowSpan, 1, m.Summary.Count - k);
                        var b = new SKRect(ColX(g, d, false), m.Summary[k].Bounds.Top, ColX(g, d + cs - 1, true), m.Summary[k + rs - 1].Bounds.Bottom);
                        Fill(canvas, b, cell.CellBackColor);
                        bool number = cell is DvDataGridSumSummaryCell or DvDataGridAverageSummaryCell;
                        DrawCellText(canvas, cell.DisplayText, TextRect(b), Util.ToColor(cell.CellTextColor ?? TextColor), number ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft, DvFontStyle.Bold);
                    }
                canvas.Restore();
            }
            Fill(canvas, new SKRect(L.Summary.Left, L.Summary.Top, L.Summary.Right, L.Summary.Top + g.Line), lineColor);   // 요약 위 선
            canvas.Restore();
        }
        #endregion

        #region Cell helpers
        /// <summary>셀 글자 색(셀 색 → 그리드 글자색).</summary>
        internal SKColor CellColor(DvDataGridCell cell) => Util.ToColor(cell.CellTextColor ?? TextColor);

        /// <summary>셀 글자 칸(좌우 여백 8px).</summary>
        internal SKRect TextRect(SKRect cell) { float p = MathF.Round(CellPad * DpiScale); return new SKRect(cell.Left + p, cell.Top, cell.Right - p, cell.Bottom); }

        /// <summary>셀 안쪽 상자 칸(둘레 3px): 입력 상자·단추·켜짐/꺼짐.</summary>
        internal SKRect BoxRect(SKRect cell) { float i = MathF.Round(BoxInset * DpiScale); return new SKRect(cell.Left + i, cell.Top + i, cell.Right - i, cell.Bottom - i); }

        /// <summary>셀 가운데 정사각형(크기 = size(96 DPI) 와 셀 높이 − 8 중 작은 쪽, 정수 픽셀). 체크 상자·램프.</summary>
        internal SKRect MarkBox(SKRect cell, float size)
        {
            float s = DpiScale, w = Math.Max(0, Math.Min(size * s, cell.Height - 8 * s));
            return SKRect.Create(MathF.Round(cell.MidX - w / 2), MathF.Round(cell.MidY - w / 2), w, w);
        }

        /// <summary>한 줄 글자(넘치면 말줄임, 줄바꿈은 공백으로). style 을 주지 않으면 그리드 글자 모양.</summary>
        internal void DrawCellText(SKCanvas canvas, string? text, SKRect r, SKColor color, ContentAlignment align, DvFontStyle? style = null)
        {
            if (string.IsNullOrEmpty(text) || r.Width <= 0) return;
            var st = style ?? FontStyle;
            Util.DrawText(canvas, Ellipsis(text, Family, FontPx, st, r.Width), Family, FontPx, st, r, color, align, false);
        }

        /// <summary>입력 역할 상자(셀 둘레 3px 안쪽): 둥근 상자, 평소 테두리 없음. 반투명 border 면(행 면을 따라감, 다크는 op3: 더 진하면 버튼과 헷갈린다). 편집 중 primary·오류 danger 테두리(면은 편집기와 같은 surface.ev3). 상자 사각형을 돌려준다.</summary>
        internal SKRect DrawInputBox(SKCanvas canvas, DvTheme theme, SKRect cell, bool editing, bool error)
        {
            var box = BoxRect(cell);
            if (box.Width <= 0 || box.Height <= 0) return box;
            string? border = error ? "danger" : editing ? "primary" : null;
            InputBox.Draw(canvas, box, border != null ? InputFill : theme.IsDark ? "border.op3" : "border.op5", border, 1, theme.CornerSmall, DpiScale);
            return box;
        }

        // 너비에 맞게 뒤를 "…" 로 줄인다(맞으면 그대로). 한 글자도 안 들어가면 첫 글자를 그대로 둔다(칸에서 잘려 보인다)
        internal static string Ellipsis(string? text, string family, float px, DvFontStyle style, float max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.ReplaceLineEndings(" ");
            if (Util.MeasureText(text, family, px, style).Width <= max) return text;
            int lo = 0, hi = text.Length - 1;   // 맞는 가장 긴 앞부분 길이
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (Util.MeasureText(text[..mid] + "…", family, px, style).Width <= max) lo = mid; else hi = mid - 1; }
            if (lo > 0 && char.IsHighSurrogate(text[lo - 1])) lo--;   // 서로게이트 쌍을 가르지 않는다
            return lo == 0 ? text[..(char.IsHighSurrogate(text[0]) && text.Length > 1 ? 2 : 1)] : text[..lo] + "…";
        }

        private static void Fill(SKCanvas canvas, SKRect r, string? color) => Fill(canvas, r, Util.ToColor(color));

        private static void Fill(SKCanvas canvas, SKRect r, SKColor c)
        {
            if (c.Alpha == 0 || r.Width <= 0 || r.Height <= 0) return;
            using var p = new SKPaint { Color = c };
            canvas.DrawRect(r, p);
        }
        #endregion
    }
}
