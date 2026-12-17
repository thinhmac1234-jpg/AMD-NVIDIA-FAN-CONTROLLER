using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Windows;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace MI50FanControl.Uninstall
{
    public partial class App : WpfApplication
    {
        public static string TargetInstallDir { get; private set; } = string.Empty;
        public static string TemporaryWorkingDirectory { get; private set; } = string.Empty;

        protected override void OnStartup(StartupEventArgs e)
        {
            if (!IsRunningAsAdministrator())
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName
                                   ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uninstall.exe"),
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    WpfMessageBox.Show(
                        $"Không thể khởi chạy trình gỡ cài đặt với quyền Administrator.\n\n{ex.Message}",
                        "Không thể gỡ cài đặt",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }

                Environment.Exit(0);
                return;
            }

            string currentExe = Environment.ProcessPath
                                ?? Process.GetCurrentProcess().MainModule?.FileName
                                ?? AppDomain.CurrentDomain.BaseDirectory;
            string currentDir = Path.GetDirectoryName(currentExe) ?? AppDomain.CurrentDomain.BaseDirectory;

            int tempArgIndex = Array.FindIndex(e.Args, arg =>
                arg.Equals("--from-temp", StringComparison.OrdinalIgnoreCase));
            if (tempArgIndex >= 0 && tempArgIndex + 1 < e.Args.Length)
            {
                TargetInstallDir = e.Args[tempArgIndex + 1];
                TemporaryWorkingDirectory = currentDir;
                base.OnStartup(e);
                return;
            }

            // A framework-dependent .NET apphost needs its companion DLL, deps.json and
            // runtimeconfig.json. Copying only Uninstall.exe to TEMP made the child process
            // fail before WPF could show the uninstaller window.
            string tempDir = Path.Combine(
                Path.GetTempPath(),
                "NVIDIA-AMD-FAN-CONTROLLER",
                "Uninstall",
                Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempDir);
                CopyUninstallerFiles(currentDir, tempDir, Path.GetFileName(currentExe));

                string tempUninstallExe = Path.Combine(tempDir, Path.GetFileName(currentExe));
                if (!File.Exists(tempUninstallExe))
                {
                    throw new FileNotFoundException("Không tìm thấy Uninstall.exe sau khi sao chép sang thư mục tạm.", tempUninstallExe);
                }

                var psi = new ProcessStartInfo
                {
                    FileName = tempUninstallExe,
                    WorkingDirectory = tempDir,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                psi.ArgumentList.Add("--from-temp");
                psi.ArgumentList.Add(currentDir);

                Process? child = Process.Start(psi);
                if (child == null)
                {
                    throw new InvalidOperationException("Windows không tạo được tiến trình Uninstall.exe trong thư mục tạm.");
                }

                Environment.Exit(0);
                return;
            }
            catch (Exception ex)
            {
                TryWriteStartupLog(ex, currentDir, tempDir);
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch { }

                WpfMessageBox.Show(
                    "Không thể chạy bản sao trình gỡ cài đặt trong thư mục TEMP. Trình gỡ sẽ thử chạy trực tiếp từ thư mục cài đặt.\n\n" + ex.Message,
                    "Cảnh báo trình gỡ cài đặt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                TargetInstallDir = currentDir;
                base.OnStartup(e);
            }
        }

        private static void CopyUninstallerFiles(string sourceDir, string targetDir, string executableName)
        {
            string[] requiredExtensions = { ".exe", ".dll", ".deps.json", ".runtimeconfig.json", ".pdb", ".config" };

            foreach (string file in Directory.EnumerateFiles(sourceDir, "Uninstall.*", SearchOption.TopDirectoryOnly))
            {
                string extension = Path.GetExtension(file);
                if (requiredExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
                    || file.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), true);
                }
            }

            // Include the apphost even if a custom build used a different file prefix.
            string sourceExe = Path.Combine(sourceDir, executableName);
            string targetExe = Path.Combine(targetDir, executableName);
            if (File.Exists(sourceExe) && !File.Exists(targetExe))
                File.Copy(sourceExe, targetExe, true);

            string iconPath = Path.Combine(sourceDir, "app.ico");
            if (File.Exists(iconPath))
                File.Copy(iconPath, Path.Combine(targetDir, "app.ico"), true);
        }

        private static void TryWriteStartupLog(Exception exception, string installDir, string tempDir)
        {
            try
            {
                string logDir = Path.Combine(Path.GetTempPath(), "NVIDIA-AMD-FAN-CONTROLLER");
                Directory.CreateDirectory(logDir);
                string logPath = Path.Combine(logDir, "uninstall-startup.log");
                File.AppendAllText(logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\r\nInstall directory: {installDir}\r\nTemp directory: {tempDir}\r\n{exception}\r\n\r\n");
            }
            catch { }
        }

        private static bool IsRunningAsAdministrator()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }
}