using Devinno.WinForms.Containers;

namespace Devinno.WinForms.Controls
{
    /// <summary>
    /// 부모 대신 그리기(투명 바탕)에서 그릴 조상들. DvControl·DvTabControl 이 같이 쓴다.
    /// </summary>
    /// <remarks>
    /// 투명 조상(DvControl·DvScrollablePanel·DvTableLayoutPanel:바탕을 다시 부모 대신 그리기로 채우고 자기 색은 그림에서 칠한다) 안에서 부모 대신 그리기를 겹치면 Save·이동이 겹친 Graphics 에서
    /// WinForms 의 바탕 칠하기(BackColor, GDI 경로)가 제자리에 칠해지지 않아 검게 남는다(같은 이동을 한 번에 하면 맞다, 확인함).
    /// 그래서 투명 조상은 건너뛰고 가장 가까운 일반 조상의 바탕을 한 번에 그린 뒤, 건너뛴 조상의 그림을 먼 쪽부터 덧그린다.
    /// </remarks>
    internal static class ParentPaint
    {
        /// <summary>
        /// 그릴 조상과, owner 의 Graphics 원점을 그 조상의 클라이언트 좌표로 옮긴 위치. 먼 조상부터이고 첫 항목만 바탕까지 그린다.
        /// </summary>
        /// <param name="owner">부모 대신 그리기를 하는 컨트롤(부모가 있어야 한다)</param>
        /// <param name="origin">그리는 Graphics 의 원점이 owner 창 왼위에서 떨어진 거리(클라이언트면 비클라이언트 여백 왼쪽·위, 창 전체면 0)</param>
        public static List<(Control Target, Point Offset)> Chain(Control owner, Point origin)
        {
            var parent = owner.Parent!;
            var screen = parent.PointToScreen(new Point(owner.Left + origin.X, owner.Top + origin.Y));
            var list = new List<(Control, Point)>();
            for (Control a = parent; ; a = a.Parent!)
            {
                list.Add((a, a.PointToClient(screen)));
                if (a is not (DvControl or DvScrollablePanel or DvTableLayoutPanel) || a.Parent is null) break;
            }
            list.Reverse();
            return list;
        }

        /// <summary>
        /// owner 의 바탕을 조상들을 대신 그려 채운다(<see cref="Chain"/> 순서). InvokePaint 가 protected 라 owner 가 자기 것을 넘긴다.
        /// </summary>
        public static void PaintBackground(Control owner, PaintEventArgs e, Action<Control, PaintEventArgs> invokePaintBackground, Action<Control, PaintEventArgs> invokePaint)
        {
            var g = e.Graphics;
            var chain = Chain(owner, Point.Empty);
            for (int i = 0; i < chain.Count; i++)
            {
                var (target, off) = chain[i];
                var state = g.Save();
                try
                {
                    g.TranslateTransform(-off.X, -off.Y);
                    var clip = e.ClipRectangle;
                    clip.Offset(off);
                    var pe = new PaintEventArgs(g, clip);   // g 는 빌려 쓴 것이라 Dispose 하지 않는다
                    if (i == 0) invokePaintBackground(target, pe);   // 건너뛴 투명 조상은 바탕 없이 그림만
                    invokePaint(target, pe);
                }
                finally { g.Restore(state); }
            }
        }
    }
}
