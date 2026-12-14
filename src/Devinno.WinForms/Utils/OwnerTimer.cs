namespace Devinno.WinForms.Utils
{
    /// <summary>컨트롤을 붙잡지 않는 타이머.</summary>
    internal static class OwnerTimer
    {
        /// <summary>
        /// Tick 마다 <paramref name="tick"/> 을 부르는 타이머를 만든다(꺼진 채). 켜진 WinForms 타이머는 GCHandle 로 살아 있으므로 컨트롤은 약한 참조로만 본다:
        /// Dispose 하지 않고 떼어내기만 한 컨트롤도 수거되고, 컨트롤이 없어졌거나 해제됐으면 타이머가 스스로 끝난다.
        /// </summary>
        /// <param name="owner">타이머를 쓰는 컨트롤</param>
        /// <param name="tick">할 일. owner 를 캡처하지 않도록 static 람다로 준다</param>
        public static System.Windows.Forms.Timer Create<T>(T owner, Action<T> tick) where T : Control
        {
            var timer = new System.Windows.Forms.Timer();
            var weak = new WeakReference<T>(owner);
            timer.Tick += (_, _) =>
            {
                if (weak.TryGetTarget(out var o) && !o.IsDisposed) tick(o);
                else timer.Dispose();
            };
            return timer;
        }
    }
}
