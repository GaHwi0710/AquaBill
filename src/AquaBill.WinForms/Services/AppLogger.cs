using System;
using System.IO;
using System.Text;

namespace AquaBill.WinForms.Services
{
    /// <summary>
    /// Ghi nhật ký kỹ thuật ra tệp cục bộ có cấu trúc, tránh nuốt lỗi im lặng.
    /// Không ghi mật khẩu hay chuỗi nhạy cảm vào log.
    /// </summary>
    public static class AppLogger
    {
        private static readonly object SyncLock = new object();

        public static string GetLogDirectory()
        {
            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = AppDomain.CurrentDomain.BaseDirectory;
            }
            return Path.Combine(baseDir, "AquaBill", "logs");
        }

        public static void Info(string source, string message)
        {
            Write("INFO", source, message, null);
        }

        public static void Warn(string source, string message, Exception ex = null)
        {
            Write("WARN", source, message, ex);
        }

        public static void Error(string source, string message, Exception ex = null)
        {
            Write("ERROR", source, message, ex);
        }

        private static void Write(string level, string source, string message, Exception ex)
        {
            try
            {
                string dir = GetLogDirectory();
                Directory.CreateDirectory(dir);
                string filePath = Path.Combine(dir, string.Format("aquabill-{0:yyyyMMdd}.log", DateTime.Now));

                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] [{2}] {3}",
                    DateTime.Now,
                    level,
                    string.IsNullOrWhiteSpace(source) ? "App" : source,
                    message ?? string.Empty);

                if (ex != null)
                {
                    sb.AppendFormat(" | {0}: {1}", ex.GetType().Name, ex.Message);
                    if (ex.InnerException != null)
                    {
                        sb.AppendFormat(" (Inner {0}: {1})", ex.InnerException.GetType().Name, ex.InnerException.Message);
                    }
                }

                sb.AppendLine();

                lock (SyncLock)
                {
                    File.AppendAllText(filePath, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Không được phép làm văng ứng dụng nếu ổ đĩa ghi log bị khóa hoặc đầy
            }
        }
    }
}
