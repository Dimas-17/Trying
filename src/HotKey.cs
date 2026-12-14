using System;
using System.Windows.Forms;

namespace DrinkReminder
{
    // A system-wide keyboard shortcut (Win+Alt+W) that works from any app.
    // Not Ctrl+Alt: Windows treats AltGr as Ctrl+Alt, so that would block characters
    // such as '|' (AltGr+W) on some keyboard layouts.
    class HotKey : NativeWindow, IDisposable
    {
        const int Id = 1;
        public const string Label = "Win+Alt+W";

        public event EventHandler Pressed;
        public bool IsRegistered { get; private set; }

        public HotKey()
        {
            CreateHandle(new CreateParams());
            IsRegistered = NativeMethods.RegisterHotKey(Handle, Id,
                NativeMethods.MOD_WIN | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.W);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == Id && Pressed != null)
            {
                Pressed(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (IsRegistered) NativeMethods.UnregisterHotKey(Handle, Id);
            IsRegistered = false;
            DestroyHandle();
        }
    }
}
