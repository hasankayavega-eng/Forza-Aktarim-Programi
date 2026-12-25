using System;
using System.Windows.Forms;

namespace ForzaServis
{
    static class Program
    {
        public static string HeadlessOtoGorevId = null;

        [STAThread]
        static void Main(string[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--otogorev", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        HeadlessOtoGorevId = args[i + 1].Trim();
                        break;
                    }
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Form1 frm = new Form1();
            if (!string.IsNullOrEmpty(HeadlessOtoGorevId))
            {
                frm.WindowState = FormWindowState.Minimized;
                frm.ShowInTaskbar = false;
                frm.Opacity = 0;
                frm.Shown += delegate
                {
                    frm.Hide();
                    try { frm.CalistirTekOtoGorevVeKapat(HeadlessOtoGorevId); }
                    finally { Application.Exit(); }
                };
            }
            Application.Run(frm);
        }
    }
}
