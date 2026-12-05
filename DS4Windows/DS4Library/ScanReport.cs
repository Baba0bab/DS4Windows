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

namespace DS4Windows
{
    /// <summary>
    /// A HID interface of a supported controller that could not be opened
    /// </summary>
    public sealed class OpenFailure
    {
        public string Path;
        public string Name;
        public int Error;
    }

    /// <summary>
    /// What happened during one controller scan. Used to log a readable
    /// summary and to decide which interfaces are worth retrying
    /// </summary>
    public sealed class ScanReport
    {
        public int HidInterfaces;
        public int Supported;
        public int AlreadyTracked;
        public int Added;
        public int SkippedBySetting;
        public int SkippedVirtual;
        public int SkippedDuplicate;
        public int Errors;
        public readonly List<string> SupportedNames = new List<string>();
        public readonly List<string> AddedNames = new List<string>();
        public readonly List<OpenFailure> OpenFailures = new List<OpenFailure>();
        // Interfaces of a supported controller refused with "access denied".
        // Usually keyboard or mouse collections reserved by Windows, so they are never retried
        public readonly List<OpenFailure> AccessDenied = new List<OpenFailure>();
        // Paths that were examined and deliberately not used. Never retried
        public readonly HashSet<string> IgnoredPaths = new HashSet<string>();
        // Ports of a GameCube adapter with no controller in them. Polled for a controller
        public readonly List<string> EmptyGameCubePorts = new List<string>();
    }
}
