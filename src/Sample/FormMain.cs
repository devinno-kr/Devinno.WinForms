using Devinno.WinForms.Controls;
using Devinno.WinForms.Datas;
using Devinno.WinForms.Dialogs;
using Devinno.WinForms.Themes;
using Devinno.WinForms.Utils;

namespace Sample
{
    public partial class FormMain : DvForm
    {
        // 설비 시뮬레이션 값. 속성 이름 = DvSparkline Series 이름(Start 가 Interval 마다 이 속성을 읽는다)
        private sealed class PlantData
        {
            public double Temp { get; set; } = 25;
            public double SetTemp { get; set; } = 150;
            public double Press { get; set; }
        }

        // 생산 실적. 속성 이름 = DvBarGraph Series 이름
        private sealed record DayProd(string Day, int Prod, int Defect);
        private sealed record LineTime(string Line, double Run, double Idle, double Alarm);
        // 그래프 오른쪽 클릭 메뉴: 누른 그래프(SourceControl)에 적용. 일시정지는 실시간 그래프만
        private void cmGraph_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            miPause.Visible = cmGraph.SourceControl == trLive;
            miPause.Text = trLive.Pause ? "재개" : "일시정지";
            cmGraph.SetIcon(miPause, trLive.Pause ? "fa-play" : "fa-pause");
            miView.Checked = cmGraph.SourceControl is DvTimeGraphBase { ValueView: true };
        }
        private void miPause_Click(object? sender, EventArgs e) => trLive.Pause = !trLive.Pause;
        private void miView_Click(object? sender, EventArgs e) { if (cmGraph.SourceControl is DvTimeGraphBase g) g.ValueView = !g.ValueView; }
        private void miEnd_Click(object? sender, EventArgs e) { if (cmGraph.SourceControl is DvTimeGraphBase g) g.ScrollPosition = float.MaxValue; }

        // 설비 목록 한 행. 속성 이름 = DvDataGrid 열 Name
        private sealed class Equip
        {
            public string Name { get; init; } = "";
            public bool Use { get; set; } = true;
            public bool Run => Use && Mode != "stop";   // 운전 램프: 사용 + 정지 아님(표시만, 읽기 전용)
            public double Setpoint { get; set; } = 50;
            public double Current { get; set; }
            public string Mode { get; set; } = "auto";
            public DateTime Check { get; set; }
        }

        private sealed record HourTemp(string Hour, double Temp, double Press);
        private sealed record HistRow(DateTime Time, double Temp, double Press);   // 속성 이름 = DvTimeGraph Series 이름

        private readonly PlantData data = new();
        private readonly System.Windows.Forms.Timer sim = new() { Interval = 500 };
        private readonly System.Windows.Forms.Timer equipTimer = new() { Interval = 1000 };
        private readonly List<Equip> equips = [];
        private readonly Random rnd = new();
        private readonly DvMessageBox msgBox = new();
        private int tick, jogX, jogY;
        private bool alarm, fillPump;
        private double level = 50;

        public FormMain()
        {
            InitializeComponent();
            DvTheme.Current.Corner = 8;
            FormCaptionBackColor = Util.ToGdiColor(Util.ToColor("surface.ev4"));
            DvTheme.Current.FontFamily = "NanumGothic";

            // 대시보드: 펌프 버튼은 누르면 명령만 보내고, 램프는 설비 상태(여기선 즉시 반영)를 따른다
            lbPump1.Click += (_, _) => lbPump1.OnOff = !lbPump1.OnOff;
            lbPump2.Click += (_, _) => lbPump2.OnOff = !lbPump2.OnOff;
            btnReset.Click += (_, _) => alarm = false;

            // 수동 조작: 조그
            btnJogUp.Click += (_, _) => Jog(0, 1);
            btnJogDown.Click += (_, _) => Jog(0, -1);
            btnJogLeft.Click += (_, _) => Jog(-1, 0);
            btnJogRight.Click += (_, _) => Jog(1, 0);
            btnJogHome.Click += (_, _) => { jogX = jogY = 0; Jog(0, 0); };

            // 수동 조작: 속도 설정은 속도 제한 범위 안에서만
            slSpeed.ValueChanged += (_, _) => slSpeed.Value = Math.Clamp(slSpeed.Value, rsLimit.RangeStart, rsLimit.RangeEnd);
            rsLimit.RangeChanged += (_, _) => slSpeed.Value = Math.Clamp(slSpeed.Value, rsLimit.RangeStart, rsLimit.RangeEnd);

            // 추세
            segScale.SelectedIndexChanged += (_, _) => sparkTrend.XScale = TimeSpan.FromMinutes(segScale.SelectedIndex switch { 0 => 1, 1 => 5, _ => 10 });
            cbTemp.CheckedChanged += (_, _) => { sparkTrend.Series[0].Visible = cbTemp.Checked; sparkTrend.Invalidate(); };
            cbSet.CheckedChanged += (_, _) => { sparkTrend.Series[1].Visible = cbSet.Checked; sparkTrend.Invalidate(); };

            // 유지보수: 점검표, 출력 강제
            DvCheckBox[] checks = [cbChk1, cbChk2, cbChk3, cbChk4, cbChk5, cbChk6];
            foreach (var c in checks) c.CheckedChanged += (_, _) => lblCheck.Text = $"{checks.Count(x => x.Checked)} / {checks.Length} 확인";
            cbArea.SelectedIndex = 0;
            // 점검 일자(달력)로 이력을 남기고, 다음 점검은 그 1주 뒤로 잡는다(사용자가 바꿀 수 있음)
            calCheck.SelectedDate = DateTime.Today;
            dtpNext.Value = DateTime.Today.AddDays(7);
            dtpNextTime.Value = DateTime.Today.AddHours(9);   // 다음 점검 시각(시간만 쓴다)
            btnCheckDone.Click += (_, _) =>
            {
                if (!checks.All(x => x.Checked)) { lblCheck.Text = "확인 안 한 항목이 있습니다"; return; }
                if (tbInspector.Text.Trim().Length == 0) { lblCheck.Text = "점검자를 입력하세요"; return; }
                var day = calCheck.SelectedDate ?? DateTime.Today;
                lblCheck.Text = $"점검 완료 {DateTime.Now:HH:mm} · {tbInspector.Text.Trim()}";
                lbHistory.Items.Insert(0, new() { Text = $"{day:MM-dd} {DateTime.Now:HH:mm} · {cbArea.SelectedItem?.Text} · {tbInspector.Text.Trim()}", IconString = "fa-circle-check" });
                dtpNext.Value = day.AddDays(7);
                lbHistory.ScrollPosition = 0;
                lbHistory.Invalidate();
            };
            foreach (var y in new[] { lbY0, lbY1, lbY2, lbY3 }) y.Click += (_, _) => y.OnOff = !y.OnOff;

            // 설정
            // 알람 램프 색: 기본은 테마의 danger, 고르면 그 색으로 고정
            cpAlarm.Value = Util.ToGdiColor(Util.ToColor("danger"));
            cpAlarm.ValueChanged += (_, _) => lampAlarm.OnColor = $"#{cpAlarm.Value.R:X2}{cpAlarm.Value.G:X2}{cpAlarm.Value.B:X2}";
            // 설정 온도: 세그먼트는 프리셋(노브를 옮김), 노브가 실제 설정값
            segSetTemp.SelectedIndexChanged += (_, _) => knSetTemp.Value = segSetTemp.SelectedIndex switch { 0 => 120, 1 => 150, _ => 180 };
            knSetTemp.ValueChanged += (_, _) => { data.SetTemp = knSetTemp.Value; nbSetTemp.Value = knSetTemp.Value; viTrendSet.Value = (int)knSetTemp.Value; };
            viTrendSet.ValueChanged += (_, _) => knSetTemp.Value = viTrendSet.Value;   // 추세 탭 설정 입력 ↔ 노브
            nbSetTemp.ValueChanged += (_, _) => knSetTemp.Value = nbSetTemp.Value;   // 숫자 입력 ↔ 노브(같은 값이면 멈춘다)
            // 부품 상자: 항목을 오른쪽 칸으로 끌어 놓는다(ItemDown 에서 Drag = true)
            tbParts.ItemDown += (_, e) => e.Drag = true;
            lblDrop.DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(typeof(DvToolBoxItem)) == true ? DragDropEffects.Copy : DragDropEffects.None;
            lblDrop.DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(typeof(DvToolBoxItem)) is not DvToolBoxItem item) return;
                lblDrop.Icon = item.IconString; lblDrop.Text = $"{item.Text} 배치됨"; lblDrop.TextColor = "text";
            };

            // 터치 모드: 입력 컨트롤이 글자 칸 대신 화면 키보드·키패드로 받는다
            cbTouch.CheckedChanged += (_, _) => { DvTheme.Current.TouchMode = cbTouch.Checked; DvTheme.NotifyChanged(); };

            // 다이얼로그: 저장 → 확인 상자, 저장 끝은 토스트(확인이 필요 없는 알림)
            btnSave.Click += (_, _) => { if (msgBox.ShowMessageBoxOkCancel("저장", "설정을 저장할까요?") == DialogResult.OK) DvToast.Show(this, "설정을 저장했습니다", DvToastKind.Success); };

            // 생산 실적: 최근 14일(스크롤), 라인별 하루 24시간 분배
            bgDay.SetDataSource("Day", Enumerable.Range(0, 14).Select(i => DateTime.Today.AddDays(i - 13)).Select(d => new DayProd($"{d:MM-dd}", rnd.Next(380, 520), rnd.Next(2, 30))));
            var lines = Enumerable.Range(1, 6).Select(i =>
            {
                double alarm = Math.Round(rnd.NextDouble() * 2, 1), idle = Math.Round(1 + rnd.NextDouble() * 5, 1);
                return new LineTime($"{i}라인", 24 - idle - alarm, idle, alarm);
            }).ToList();
            bgLine.SetDataSource("Line", lines);
            cgLine.SetDataSource("Line", lines);   // 같은 데이터를 원형으로: 라인 하나씩 ◀▶
            // 시간별 온도·압력: 08~20시, 축은 시리즈별(단위가 다름)
            lgHourly.SetDataSource("Hour", Enumerable.Range(8, 13).Select(h =>
            {
                double t = 60 + 25 * Math.Sin((h - 8) / 12.0 * Math.PI) + rnd.NextDouble() * 4;
                return new HourTemp($"{h:00}시", Math.Round(t, 1), Math.Round(2 + t / 40 + rnd.NextDouble() * 0.2, 2));
            }));
            // 어제 하루 기록(1분 간격): 08~20시 가동, 03:00~03:20 센서 끊김(선이 끊긴다), 14:37 과열 한 번(축 위 끝에 붙고 값 보기에는 실제 값)
            var yday = DateTime.Today.AddDays(-1); double ht = 30;
            tgHist.SetDataSource("Time", Enumerable.Range(0, 1441).Select(i =>
            {
                bool run = i >= 8 * 60 && i < 20 * 60;
                ht += ((run ? 150 : 28) - ht) * 0.03 + (rnd.NextDouble() - 0.5) * 1.2;
                double temp = i is >= 180 and < 200 ? double.NaN : i == 14 * 60 + 37 ? 212 : ht;
                return new HistRow(yday.AddMinutes(i), Math.Round(temp, 1), Math.Round(run ? 2 + ht / 40 : ht / 100, 2));
            }).ToList());
            SetupEquipGrid();
            SetupAlarms();
            Shown += (_, _) => bgDay.ScrollPosition = float.MaxValue;   // 배치가 끝난 뒤 최근 날짜(끝)로

            sparkDash.Start(data);
            sparkTrend.Start(data);
            trLive.Start(data);
            sim.Tick += Sim_Tick;
            sim.Start();
        }

        private void Sim_Tick(object? sender, EventArgs e)
        {
            tick++;
            bool run = tbRun.Checked;
            data.Temp += ((run ? data.SetTemp : 25) - data.Temp) * 0.04 + (rnd.NextDouble() - 0.5) * 1.5;
            data.Press = Math.Max(0, (run ? 2 + data.Temp / 40 : data.Temp / 100) + (rnd.NextDouble() - 0.5) * 0.2);
            bool hot = data.Temp > 170;
            if (data.Temp > 175) alarm = true;

            gaugeTemp.Value = data.Temp;
            gaugeTemp.BarColor1 = hot ? "danger" : "primary";
            mtrPress.Value = data.Press;
            vlTemp.Value = data.Temp;

            slState.State = alarm ? 3 : hot ? 2 : run ? 1 : 0;
            lampHeater.OnOff = run && data.Temp < data.SetTemp;
            lampPump1.OnOff = lbPump1.OnOff;
            lampPump2.OnOff = lbPump2.OnOff;
            lampAlarm.OnOff = alarm && tick % 2 == 0;   // 알람은 깜빡임

            vlTrendTemp.Value = data.Temp;
            vlTrendPress.Value = data.Press;

            // 컨베이어(모터 토글 '컨베이어'가 켜졌을 때)는 설정 속도로 틱당 2 Hz 씩 따라감
            double target = tgM1.Checked ? slSpeed.Value : 0;
            prgSpeed.Value += Math.Clamp(target - prgSpeed.Value, -2, 2);

            // 탱크: 급수 범위 하한에서 펌프 켜고 상한에서 끔
            if (level <= rsPump.RangeStart) fillPump = true;
            if (level >= rsPump.RangeEnd) fillPump = false;
            level = Math.Clamp(level + (fillPump ? 2.5 : 0) - slDrain.Value * 0.03, 0, 100);
            prgLevel.Value = level;
            lampFill.OnOff = fillPump;

            lampX1.OnOff = jogX == 0 && jogY == 0;
            lampX2.OnOff = run && tick % 8 < 4;
            lampX3.OnOff = run && tick % 8 >= 4;
            lampX4.OnOff = true;
            lampX5.OnOff = data.Press < 6;
            lampX6.OnOff = tick % 40 < 20;
            lampX7.OnOff = !lampX6.OnOff;
        }

        // 설비 목록: 설정값·사용·모드·점검 시각은 셀에서 바로 고치고, 현재값은 1초마다 설정값을 따라간다
        private void SetupEquipGrid()
        {
            dgEquip.SelectionMode = DvDataGridSelectionMode.Single;
            dgEquip.Columns.AddRange([
                new DvDataGridLabelColumn { Name = "Name", HeaderText = "설비", Fixed = true, Size = "100px", UseSort = true, UseFilter = true },
                new DvDataGridLampColumn { Name = "Run", HeaderText = "운전", Size = "60px" },
                new DvDataGridInputNumberColumn<double> { Name = "Setpoint", HeaderText = "설정값", Minimum = 0, Maximum = 100, Format = "0.0", Size = "100px", UseSort = true },
                new DvDataGridNumberColumn<double> { Name = "Current", HeaderText = "현재값", Format = "0.0", Size = "90px", UseSort = true },
                new DvDataGridInputBoolColumn { Name = "Use", HeaderText = "사용", OnText = "사용", OffText = "중지", Size = "120px" },
                new DvDataGridInputComboColumn { Name = "Mode", HeaderText = "모드", Size = "120px", UseFilter = true,
                    Items = [new() { Value = "auto", Text = "자동", IconString = "fa-rotate" }, new() { Value = "manual", Text = "수동", IconString = "fa-hand" }, new() { Value = "stop", Text = "정지", IconString = "fa-stop" }] },
                new DvDataGridInputTimeColumn { Name = "Check", HeaderText = "다음 점검", Format = "MM-dd HH:mm", Size = "*" },
                new DvDataGridButtonColumn { HeaderText = "리셋", Text = "리셋", IconString = "fa-rotate-left", Size = "90px" }]);
            dgEquip.SummaryRows.Add(new DvDataGridSumSummaryRow { Title = "합계" });   // 숫자 열(설정값·현재값) 합계, 필터된 행만

            string[] modes = ["auto", "auto", "manual", "auto", "stop"];
            for (int i = 0; i < 20; i++)
                equips.Add(new Equip { Name = $"{i / 5 + 1}라인-{i % 5 + 1:00}", Use = i % 7 != 3, Setpoint = 30 + rnd.Next(0, 14) * 5, Mode = modes[i % 5], Check = DateTime.Today.AddDays(1 + i % 6).AddHours(9 + i % 4) });
            dgEquip.SetDataSource(equips);

            dgEquip.CellButtonClick += (_, e) =>
            {
                if (e.Cell.Row.Source is not Equip eq) return;
                eq.Setpoint = 50; eq.Current = 0;   // 리셋: 설정값 기본, 현재값 0에서 다시
                foreach (var s in dgEquip.SummaryRows) s.Calculate();
                dgEquip.Invalidate();
            };
            // 값만 바뀌므로 다시 연결(ResetDataSource)하지 않고 요약만 다시 계산해 그린다(편집·스크롤·선택 유지)
            equipTimer.Tick += (_, _) =>
            {
                foreach (var eq in equips)
                    eq.Current = Math.Max(0, eq.Current + ((eq.Run ? eq.Setpoint : 0) - eq.Current) * 0.3 + (eq.Run ? (rnd.NextDouble() - 0.5) * 2 : 0));
                foreach (var s in dgEquip.SummaryRows) s.Calculate();
                dgEquip.Invalidate();
            };
            components?.Add(equipTimer);   // 폼과 함께 Dispose
            equipTimer.Start();
        }

        // 알람: 발생·확인은 앱이 하고, 배너·목록은 같은 목록을 받아 보여 주기만 한다
        private readonly List<DvAlarmItem> alarms = [];
        private long alarmId;

        private void SetupAlarms()
        {
            string[][] msgs = [["취수 펌프 #2 과전류 트립", "비상정지 버튼 동작 (라인 2)", "보일러 압력 상한 초과"],
                               ["탱크 T-101 수위 상한 근접", "공기 압축기 토출 온도 높음", "냉각수 유량 낮음"],
                               ["필터 F-3 차압 점검 권장", "PLC1 통신 재시도 3회", "윤활유 교체 주기 도래"]];
            void Raise(DvAlarmPriority p, int minAgo = 0, bool acked = false)
            {
                var m = msgs[(int)p];
                var t = DateTime.Now.AddMinutes(-minAgo);
                alarms.Add(new DvAlarmItem { Id = ++alarmId, Time = t, Priority = p, Message = m[(int)(alarmId % m.Length)], Source = "PLC1", Acked = acked, AckTime = acked ? t.AddMinutes(2) : null });
                ShowAlarms();
            }
            void Ack(DvAlarmItem a)
            {
                if (a.Acked) return;
                a.Acked = true; a.AckTime = DateTime.Now;
                ShowAlarms();
            }

            Raise(DvAlarmPriority.Minor, 95, true); Raise(DvAlarmPriority.Major, 40, true); Raise(DvAlarmPriority.Critical, 12, true);
            Raise(DvAlarmPriority.Major, 6); Raise(DvAlarmPriority.Minor, 3);

            btnRaiseCrit.Click += (_, _) => Raise(DvAlarmPriority.Critical);
            btnRaiseMajor.Click += (_, _) => Raise(DvAlarmPriority.Major);
            btnRaiseMinor.Click += (_, _) => Raise(DvAlarmPriority.Minor);
            btnAckAll.Click += (_, _) => { foreach (var a in alarms) if (!a.Acked) { a.Acked = true; a.AckTime = DateTime.Now; } ShowAlarms(); };
            abBanner.AckRequested += (_, e) => Ack(e.Item);
            alList.AckRequested += (_, e) => Ack(e.Item);
        }

        private void ShowAlarms() { abBanner.Items = alarms; alList.Items = alarms; }

        private void Jog(int dx, int dy)
        {
            int step = segSpeed.SelectedIndex switch { 1 => 5, 2 => 10, _ => 1 };
            jogX += dx * step;
            jogY += dy * step;
            lblPos.Text = $"X {jogX}   Y {jogY}";
        }
    }
}
