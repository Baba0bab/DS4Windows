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

using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Media;
using DS4Windows;
using DS4WinWPF.Translations;

namespace DS4WinWPF.DS4Forms.ViewModels
{
    /// <summary>
    /// One row of the Drivers group in the Settings tab
    /// </summary>
    public class DriverStatusItem : INotifyPropertyChanged
    {
        private static readonly Brush UnknownBrush = Frozen(Color.FromRgb(0x9E, 0x9E, 0x9E));
        private static readonly Brush NotInstalledBrush = Frozen(Color.FromRgb(0x9E, 0x9E, 0x9E));
        private static readonly Brush BrokenBrush = Frozen(Color.FromRgb(0xE5, 0x39, 0x35));
        private static readonly Brush OutdatedBrush = Frozen(Color.FromRgb(0xFB, 0x8C, 0x00));
        private static readonly Brush UpToDateBrush = Frozen(Color.FromRgb(0x43, 0xA0, 0x47));

        public string Name { get; }

        private Brush statusBrush = UnknownBrush;
        public Brush StatusBrush => statusBrush;

        private string summary = "…";
        /// <summary>Short text shown next to the name</summary>
        public string Summary => summary;

        private string details = string.Empty;
        /// <summary>Tooltip text</summary>
        public string Details => details;

        private bool showDeviceManagerLink;
        /// <summary>Several driver instances found: offer to open Device Manager</summary>
        public bool ShowDeviceManagerLink => showDeviceManagerLink;

        public event PropertyChangedEventHandler PropertyChanged;

        public DriverStatusItem(string name)
        {
            Name = name;
        }

        public void Update(DriverStatusInfo info)
        {
            statusBrush = info.Level switch
            {
                DriverStatusLevel.NotInstalled => NotInstalledBrush,
                DriverStatusLevel.Broken => BrokenBrush,
                DriverStatusLevel.Outdated => OutdatedBrush,
                DriverStatusLevel.UpToDate => UpToDateBrush,
                _ => UnknownBrush,
            };

            string reasonText = ReasonText(info);
            summary = string.IsNullOrEmpty(info.DriverVersion) ?
                reasonText : $"{info.DriverVersion} ({reasonText})";

            List<string> lines = new List<string>();
            lines.Add(reasonText);
            if (info.Reason == DriverStatusReason.DuplicateInstances)
            {
                lines.Add(string.Format(Strings.DriverStatusDuplicateTip, info.InstanceCount));
            }

            if (info.ControlDeviceBusy)
            {
                lines.Add(Strings.DriverStatusControlBusyTip);
            }

            if (!string.IsNullOrEmpty(info.DriverVersion))
            {
                lines.Add(string.Format(Strings.DriverStatusDriverVersion, info.DriverVersion));
            }

            if (!string.IsNullOrEmpty(info.PackageVersion))
            {
                lines.Add(string.Format(Strings.DriverStatusPackageVersion, info.PackageVersion));
            }

            lines.Add(string.Format(Strings.DriverStatusLatestVersion,
                info.LatestPackageVersion, info.LatestDriverVersion));

            string fixText = FixText(info);
            if (!string.IsNullOrEmpty(fixText))
            {
                lines.Add(string.Empty);
                lines.Add(fixText);
            }

            details = string.Join("\n", lines);
            showDeviceManagerLink = info.Reason == DriverStatusReason.DuplicateInstances;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusBrush)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Details)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowDeviceManagerLink)));
        }

        /// <summary>
        /// What the user can do about the current state, or empty when nothing is needed
        /// </summary>
        private static string FixText(DriverStatusInfo info)
        {
            return info.Reason switch
            {
                DriverStatusReason.NotInstalled => Strings.DriverStatusFixInstall,
                DriverStatusReason.Obsolete => Strings.DriverStatusFixUpdate,
                DriverStatusReason.UpdateAvailable => Strings.DriverStatusFixUpdate,
                DriverStatusReason.NotResponding => Strings.DriverStatusFixNotResponding,
                DriverStatusReason.DuplicateInstances => Strings.DriverStatusDuplicateFix,
                _ => string.Empty,
            };
        }

        private static string ReasonText(DriverStatusInfo info)
        {
            return info.Reason switch
            {
                DriverStatusReason.NotInstalled => Strings.DriverStatusNotInstalled,
                DriverStatusReason.Obsolete => Strings.DriverStatusObsolete,
                DriverStatusReason.NotResponding => Strings.DriverStatusNotResponding,
                DriverStatusReason.UpdateAvailable => Strings.DriverStatusUpdateAvailable,
                DriverStatusReason.DuplicateInstances => Strings.DriverStatusDuplicate,
                DriverStatusReason.UpToDate => Strings.DriverStatusUpToDate,
                _ => "…",
            };
        }

        private static Brush Frozen(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
