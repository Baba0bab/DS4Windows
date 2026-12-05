/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using HttpProgress;
using NonFormTimer = System.Timers.Timer;

namespace DS4WinWPF.DS4Forms
{
    /// <summary>
    /// Interaction logic for WelcomeDialog.xaml
    /// </summary>
    public partial class WelcomeDialog : Window
    {
        private const string InstallerDL1_16 =
            "https://github.com/nefarius/ViGEmBus/releases/download/setup-v1.16.116/ViGEmBus_Setup_1.16.116.exe";
        private const string InstallerDLX64 =
            "https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe";
        private const string InstallerDLX86 =
            "https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe";

        private const string InstallerHidHideX64 = "https://github.com/nefarius/HidHide/releases/download/v1.5.230.0/HidHide_1.5.230_x64.exe";
        private const string InstallerFakerInputX64 = "https://github.com/Ryochan7/FakerInput/releases/download/v0.1.0/FakerInput_0.1.0_x64.msi";
        private const string InstallerFakerInputX86 = "https://github.com/Ryochan7/FakerInput/releases/download/v0.1.0/FakerInput_0.1.0_x86.msi";

        private const string InstFileName1_16 = "ViGEmBus_Setup_1.16.116.exe";
        private string InstFileNameX64 = Path.GetFileName(InstallerDLX64);
        private string InstFileNameX86 = Path.GetFileName(InstallerDLX86);
        private string tempInstFileName;

        private string InstHidHideFileNameX64 = Path.GetFileName(InstallerHidHideX64);

        private string installFakerInputDL = "";
        private string instFakerInputFileName = "";

        // Default to latest known ViGEmBus installer
        private string installDL = InstallerDLX64;
        private string installFileName;

        Process monitorProc;
        NonFormTimer monitorTimer;

        public WelcomeDialog(bool loadConfig = false)
        {
            if (loadConfig)
            {
                DS4Windows.Global.FindConfigLocation();
                DS4Windows.Global.Load();
                //DS4Windows.Global.SetCulture(DS4Windows.Global.UseLang);
            }

            InitializeComponent();

            // Establish default before system checks
            installFileName = InstFileNameX64;

            // Run checks for compatible version of ViGEmBus
            if (!DS4Windows.Global.IsWin10OrGreater())
            {
                installDL = InstallerDL1_16;
                installFileName = InstFileName1_16;
            }
            else if (!Environment.Is64BitOperatingSystem)
            {
                installDL = InstallerDLX86;
                installFileName = InstFileNameX86;
            }

            // Run checks for FakerInput driver
            if (DS4Windows.Global.IsWin8OrGreater())
            {
                if (Environment.Is64BitOperatingSystem)
                {
                    installFakerInputDL = InstallerFakerInputX64;
                    instFakerInputFileName = new FileInfo(InstallerFakerInputX64).Name;
                }
                else if (!Environment.Is64BitOperatingSystem)
                {
                    installDL = InstallerDLX86;
                    installFileName = InstFileNameX86;

                    installFakerInputDL = InstallerFakerInputX86;
                    instFakerInputFileName = new FileInfo(InstallerFakerInputX86).Name;
                }
            }
            else
            {
                step5FakerInputPanel.IsEnabled = false;
            }

            tempInstFileName = Path.Combine(Path.GetTempPath(), $"{installFileName}.tmp");

            // HidHide requires Windows 10 (or later) x64
            if (!IsHidHideControlCompatible())
            {
                step4HidHidePanel.IsEnabled = false;
            }
        }

        private bool IsHidHideControlCompatible()
        {
            // HidHide requires Windows 10 (or later) x64
            return DS4Windows.Global.IsWin10OrGreater() &&
                Environment.Is64BitOperatingSystem;
        }

        private bool IsFakerInputControlCompatible()
        {
            // FakerInput works on Windows 8.1 and later. Going to attempt
            // to support x64 and x86 arch
            return DS4Windows.Global.IsWin8OrGreater();
        }

        private void FinishedBtn_Click(object sender, RoutedEventArgs e)
        {
            // No timer when nothing was installed: Finished used to crash then
            monitorTimer?.Stop();
            monitorTimer = null;

            this.Close();
        }

        /// <summary>
        /// Delete a leftover installer file. A file still held by a previous
        /// installer is left in place instead of crashing
        /// </summary>
        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
        }

        /// <summary>
        /// Download an installer to the temporary folder and start it.
        /// Returns null when the download failed or the administrator prompt
        /// was declined: those used to crash DS4Windows
        /// </summary>
        private async System.Threading.Tasks.Task<Process> DownloadAndLaunchInstallerAsync(string url,
            string fileName, IProgress<ICopyProgress> progress)
        {
            string tempFilename = Path.Combine(Path.GetTempPath(), $"{fileName}.tmp");
            string finalFilename = Path.Combine(Path.GetTempPath(), fileName);
            try
            {
                TryDeleteFile(tempFilename);
                TryDeleteFile(finalFilename);

                bool success;
                using (var downloadStream = new FileStream(tempFilename, FileMode.Create))
                {
                    HttpResponseMessage response = await App.requestClient.GetAsync(url,
                        downloadStream, progress);
                    success = response.IsSuccessStatusCode;
                }

                if (!success)
                {
                    TryDeleteFile(tempFilename);
                    return null;
                }

                File.Move(tempFilename, finalFilename, true);

                ProcessStartInfo startInfo = new ProcessStartInfo(finalFilename);
                startInfo.UseShellExecute = true; // Needed to run program as admin
                return Process.Start(startInfo);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException ||
                ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception ||
                ex is OperationCanceledException || ex is InvalidOperationException)
            {
                // No network, file held by another program, or administrator
                // prompt declined
                TryDeleteFile(tempFilename);
                return null;
            }
        }

        /// <summary>
        /// Check every second whether the installer has exited, then report
        /// the result. Errors end the check and give the buttons back
        /// </summary>
        private void StartInstallMonitor(string fileName, Func<bool> isInstalled,
            System.Windows.Controls.Button button)
        {
            monitorTimer = new NonFormTimer();
            monitorTimer.Elapsed += (sender, e) =>
            {
                NonFormTimer timer = (NonFormTimer)sender;
                timer.Stop();
                bool finished = false;
                bool installed = false;
                try
                {
                    if (monitorProc == null || monitorProc.HasExited)
                    {
                        installed = isInstalled();
                        TryDeleteFile(Path.Combine(Path.GetTempPath(), fileName));
                        finished = true;
                    }
                }
                catch (Exception)
                {
                    // Process or driver state could not be read
                    finished = true;
                }

                if (!finished)
                {
                    timer.Start();
                    return;
                }

                Dispatcher.BeginInvoke((Action)(() =>
                {
                    button.Content = installed ? Properties.Resources.InstallComplete :
                        Properties.Resources.InstallFailed;
                    EnableControls(true);
                }));
            };
            monitorTimer.Start();
        }

        private void VigemInstallBtn_Click(object sender, RoutedEventArgs e)
        {
            EnableControls(false);
            ViGEmDownloadLaunch();

            /*WebClient wb = new WebClient();
            wb.DownloadFileAsync(new Uri(InstallerDL), exepath + $"\\{installFileName}");

            wb.DownloadProgressChanged += wb_DownloadProgressChanged;
            wb.DownloadFileCompleted += wb_DownloadFileCompleted;
            */
        }

        private async void ViGEmDownloadLaunch()
        {
            Progress<ICopyProgress> progress = new Progress<ICopyProgress>(x => // Please see "Notes on IProgress<T>"
            {
                // This is your progress event!
                // It will fire on every buffer fill so don't do anything expensive.
                // Writing to the console IS expensive, so don't do the following in practice...
                vigemInstallBtn.Content = Properties.Resources.Downloading.Replace("*number*%",
                    x.PercentComplete.ToString("P"));
                //Console.WriteLine(x.PercentComplete.ToString("P"));
            });

            monitorProc = await DownloadAndLaunchInstallerAsync(installDL, installFileName, progress);
            if (monitorProc != null)
            {
                vigemInstallBtn.Content = Properties.Resources.Installing;
                EnableControls(false);

                StartInstallMonitor(installFileName, () =>
                {
                    // Retrieve info about installed ViGEmBus device if found
                    DS4Windows.Global.RefreshViGEmBusInfo();
                    return DS4Windows.Global.IsViGEmBusInstalled();
                }, vigemInstallBtn);
            }
            else
            {
                vigemInstallBtn.Content = Properties.Resources.InstallFailed;
                EnableControls(true);
            }
        }

        private void Step2Btn_Click(object sender, RoutedEventArgs e)
        {
            // A web address needs the shell: Process.Start(url) alone always
            // failed on .NET and crashed DS4Windows
            OpenWithShell("http://www.microsoft.com/accessories/en-gb/d/xbox-360-controller-for-windows");
        }

        private void BluetoothSetLink_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using Process temp = Process.Start("control", "bthprops.cpl");
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
            }
        }

        private static void OpenWithShell(string target)
        {
            try
            {
                using Process temp = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
            }
        }

        private void HidHideInstall_Click(object sender, RoutedEventArgs e)
        {
            EnableControls(false);
            HidHideDownloadLaunch();
        }

        private async void HidHideDownloadLaunch()
        {
            Progress<ICopyProgress> progress = new Progress<ICopyProgress>(x => // Please see "Notes on IProgress<T>"
            {
                // This is your progress event!
                // It will fire on every buffer fill so don't do anything expensive.
                // Writing to the console IS expensive, so don't do the following in practice...
                hidHideInstallBtn.Content = Properties.Resources.Downloading.Replace("*number*%",
                    x.PercentComplete.ToString("P"));
                //Console.WriteLine(x.PercentComplete.ToString("P"));
            });

            monitorProc = await DownloadAndLaunchInstallerAsync(InstallerHidHideX64, InstHidHideFileNameX64, progress);
            if (monitorProc != null)
            {
                hidHideInstallBtn.Content = Properties.Resources.Installing;
                StartInstallMonitor(InstHidHideFileNameX64, DS4Windows.Global.IsHidHideInstalled,
                    hidHideInstallBtn);
            }
            else
            {
                hidHideInstallBtn.Content = Properties.Resources.InstallFailed;
                EnableControls(true);
            }
        }

        private void FakerInputInstallBtn_Click(object sender, RoutedEventArgs e)
        {
            EnableControls(false);
            FakerInputDownloadLaunch();
        }

        private async void FakerInputDownloadLaunch()
        {
            Progress<ICopyProgress> progress = new Progress<ICopyProgress>(x => // Please see "Notes on IProgress<T>"
            {
                // This is your progress event!
                // It will fire on every buffer fill so don't do anything expensive.
                // Writing to the console IS expensive, so don't do the following in practice...
                fakerInputInstallBtn.Content = Properties.Resources.Downloading.Replace("*number*%",
                    x.PercentComplete.ToString("P"));
                //Console.WriteLine(x.PercentComplete.ToString("P"));
            });

            monitorProc = await DownloadAndLaunchInstallerAsync(installFakerInputDL, instFakerInputFileName, progress);
            if (monitorProc != null)
            {
                fakerInputInstallBtn.Content = Properties.Resources.Installing;
                StartInstallMonitor(instFakerInputFileName, DS4Windows.Global.IsFakerInputInstalled,
                    fakerInputInstallBtn);
            }
            else
            {
                fakerInputInstallBtn.Content = Properties.Resources.InstallFailed;
                EnableControls(true);
            }
        }

        private void EnableControls(bool on)
        {
            vigemInstallBtn.IsEnabled = on;
            step4HidHidePanel.IsEnabled = on;
            step5FakerInputPanel.IsEnabled = on;

            // Perform compatibility checks for controls that might need
            // to be disabled when on is set to true
            if (on)
            {
                LateControlsCheck();
            }
        }

        /// <summary>
        /// Possibly disable some controls for components that are not compatible
        /// with the installed version of Windows or system configuration
        /// </summary>
        private void LateControlsCheck()
        {
            step4HidHidePanel.IsEnabled = IsHidHideControlCompatible();
            step5FakerInputPanel.IsEnabled = IsFakerInputControlCompatible();
        }
    }

    public class WelcomeDialogResourcePaths
    {
        public string PairmodePNG { get => $"{DS4Windows.Global.RESOURCES_PREFIX}/Pairmode.png"; }
    }
}
