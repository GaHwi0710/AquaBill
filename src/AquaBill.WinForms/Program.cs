using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using AquaBill.WinForms.Forms;

namespace AquaBill.WinForms
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            if (Environment.OSVersion.Version.Major >= 6)
            {
                try { SetProcessDPIAware(); } catch { }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            Application.Run(new DangNhap());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            UiTheme.ShowMessage(
                "Đã xảy ra lỗi khi xử lý thao tác: " + e.Exception.Message,
                "AquaBill",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null)
            {
                UiTheme.ShowMessage(
                    "Lỗi hệ thống không mong muốn: " + ex.Message,
                    "AquaBill",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
