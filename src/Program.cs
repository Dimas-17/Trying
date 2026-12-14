using System;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Drink Reminder")]
[assembly: System.Reflection.AssemblyProduct("Drink Reminder")]
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]

namespace DrinkReminder
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool isNew;
            using (Mutex mutex = new Mutex(true, @"Local\DrinkReminder_SingleInstance", out isNew))
            {
                if (!isNew)
                {
                    MessageBox.Show("Drink Reminder is already running. Look for the water drop near the clock.",
                        "Drink Reminder", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Sharp text and correct sizes on high-DPI screens.
                try { NativeMethods.SetProcessDPIAware(); }
                catch (EntryPointNotFoundException) { }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
                GC.KeepAlive(mutex);
            }
        }
    }
}
