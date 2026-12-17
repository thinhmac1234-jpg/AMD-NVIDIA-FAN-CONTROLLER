using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace MI50FanControl.Uninstall
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void UninstallBtn_Click(object sender, RoutedEventArgs e)
        {
            CancelBtn.IsEnabled = false;
            UninstallBtn.Visibility = Visibility.Collapsed;
            UninstallProgressBar.Visibility = Visibility.Visible;

            StatusTitleText.Text = "Đang gỡ cài đặt NVIDIA/AMD FAN CONTROLLER...";
            StatusDescText.Text = "Đang dừng tiến trình, dọn dẹp registry, xóa sạch toàn bộ file và thư mục...";

            try
            {
                await Task.Run(() => PerformUninstall());

                UninstallProgressBar.Visibility = Visibility.Collapsed;
                StatusTitleText.Text = "Gỡ cài đặt hoàn tất!";
                StatusDescText.Text = "NVIDIA/AMD FAN CONTROLLER đã được gỡ khỏi máy tính.";
            }
            catch (Exception ex)
            {
                UninstallProgressBar.Visibility = Visibility.Collapsed;
                StatusTitleText.Text = "Gỡ cài đặt chưa hoàn tất";
                StatusDescText.Text = $"Một số thao tác gặp lỗi: {ex.Message}";
            }

            CloseBtn.Visibility = Visibility.Visible;
        }

        private void PerformUninstall()
        {
            string installDir = App.TargetInstallDir;
            if (string.IsNullOrWhiteSpace(installDir))
            {
                installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "MI50FanControl");
            }

            // 1. Dừng triệt để tất cả tiến trình liên quan
            KillProcess("MI50FanControl");
            KillProcess("speedfan");
            KillProcess("instspeedfan");
            Thread.Sleep(500);

            // 2. Dừng và gỡ bỏ driver service speedfan nếu có
            try
            {
                var psiStop = new ProcessStartInfo("sc.exe", "stop speedfan") { CreateNoWindow = true, UseShellExecute = false };
                Process.Start(psiStop)?.WaitForExit(1500);

                var psiDel = new ProcessStartInfo("sc.exe", "delete speedfan") { CreateNoWindow = true, UseShellExecute = false };
                Process.Start(psiDel)?.WaitForExit(1500);
            }
            catch { }

            // 3. Xóa sạch phím tắt Desktop và Start Menu
            try
            {
                string userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string publicDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
                foreach (string shortcutName in new[] { "MI50 Fan Control.lnk", "NVIDIA-AMD FAN CONTROLLER.lnk" })
                {
                    string userShortcut = Path.Combine(userDesktop, shortcutName);
                    string publicShortcut = Path.Combine(publicDesktop, shortcutName);
                    if (File.Exists(userShortcut)) File.Delete(userShortcut);
                    if (File.Exists(publicShortcut)) File.Delete(publicShortcut);
                }

                string userStartMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MI50FanControl");
                if (Directory.Exists(userStartMenu)) Directory.Delete(userStartMenu, true);

                string commonStartMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "MI50FanControl");
                if (Directory.Exists(commonStartMenu)) Directory.Delete(commonStartMenu, true);
            }
            catch { }

            // 4. Xóa sạch các mục Registry
            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    runKey?.DeleteValue("MI50FanControl", false);
                }
                using (var runKeyLM = Registry.LocalMachine.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    runKeyLM?.DeleteValue("MI50FanControl", false);
                }

                using (var unKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                {
                    unKey?.DeleteSubKeyTree("MI50FanControl", false);
                }
                using (var unKeyL = Registry.LocalMachine.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                {
                    unKeyL?.DeleteSubKeyTree("MI50FanControl", false);
                }

                Registry.CurrentUser.DeleteSubKeyTree(@"Software\MI50FanControl", false);
            }
            catch { }

            // 5. Xóa sạch thư mục cấu hình AppData của người dùng
            try
            {
                string localAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MI50FanControl");
                if (Directory.Exists(localAppData)) Directory.Delete(localAppData, true);

                string roamingAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MI50FanControl");
                if (Directory.Exists(roamingAppData)) Directory.Delete(roamingAppData, true);
            }
            catch { }

            // 6. Xóa sạch 100% toàn bộ thư mục cài đặt phần mềm
            try
            {
                if (Directory.Exists(installDir))
                {
                    // Lớp 1: Xóa đệ quy .NET
                    DeleteDirectoryRecursively(installDir);

                    // Lớp 2: Xóa bằng lệnh cmd rd /s /q
                    if (Directory.Exists(installDir))
                    {
                        var cmdPsi = new ProcessStartInfo("cmd.exe", $"/c rd /s /q \"{installDir}\"")
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        Process.Start(cmdPsi)?.WaitForExit(10000);
                    }

                    // Lớp 3: Xóa bằng PowerShell
                    if (Directory.Exists(installDir))
                    {
                        string escapedInstallDir = installDir.Replace("'", "''");
                        var psPsi = new ProcessStartInfo("powershell.exe")
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        psPsi.ArgumentList.Add("-NoProfile");
                        psPsi.ArgumentList.Add("-Command");
                        psPsi.ArgumentList.Add($"Remove-Item -LiteralPath '{escapedInstallDir}' -Recurse -Force -ErrorAction SilentlyContinue");
                        Process.Start(psPsi)?.WaitForExit(10000);
                    }
                }
            }
            catch { }

            // Do not report success when Windows still has files locked or access denied.
            if (Directory.Exists(installDir))
            {
                throw new IOException($"Không thể xóa hết thư mục cài đặt: {installDir}. Hãy đóng các tiến trình liên quan rồi thử lại.");
            }
        }

        private static void KillProcess(string procName)
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName(procName))
                {
                    try
                    {
                        proc.Kill();
                        proc.WaitForExit(1500);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void DeleteDirectoryRecursively(string targetDir)
        {
            if (!Directory.Exists(targetDir)) return;

            string[] files = Directory.GetFiles(targetDir);
            string[] dirs = Directory.GetDirectories(targetDir);

            foreach (string file in files)
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                }
                catch { }
            }

            foreach (string dir in dirs)
            {
                DeleteDirectoryRecursively(dir);
            }

            try
            {
                Directory.Delete(targetDir, true);
            }
            catch { }
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}