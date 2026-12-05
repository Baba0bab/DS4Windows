## Version 4.2.4

**GameCube controllers**
* GameCube controller adapters in PC mode (Mayflash and compatible, USB 0079:1846) are now supported. Each port with a controller shows up as its own controller, "GameCube Adapter (port N)", and drives a virtual Xbox 360 controller
* Turn it on with "GameCube Adapter Support" in Device Options or in the first launch window. It is off by default, like the other controllers that are not a DS4
* A, B, X and Y keep their meaning, Z is R1 and Start is Options. Pressing L or R all the way down counts as a fully pressed trigger
* The rest position of the sticks and triggers is taken when the controller is found. Hold X + Y + Start for 3 seconds to recalibrate, as on a GameCube
* Rumble works when the adapter's power cable is plugged in
* A controller plugged in or out of an adapter port is detected within a second, and empty ports are not listed as controllers
* Each port keeps the same address from one session to the next, so linked profiles keep working

**Stability**
* An error in a window no longer closes DS4Windows: it is written to the log and DS4Windows keeps running
* An error while reading a controller, in the OSC or UDP server, or while plugging or unplugging a virtual controller is written to the log instead of closing DS4Windows
* Unplugging a controller while the window was updating the controller list could freeze DS4Windows
* DS4Windows starts even when one of its settings files (Profiles.xml, Actions.xml, LinkedProfiles.xml, Auto Profiles.xml, OutputSlots.xml) is held by another program or damaged: the problem is written to the log. A damaged profile no longer crashes when it is loaded
* Auto profiles no longer crash when a program shows a window with a very long title
* Malformed OSC messages no longer crash DS4Windows
* Selecting a DS3 controller in Device Options no longer crashes

**Fixes**
* Auto profiles, profile switching by swiping on the touchpad and the controller readout of the profile editor no longer stop for good after an error
* An error while checking the HidHide whitelist at startup no longer keeps the service from starting
* The command line commands (changeledcolor, loadprofile), the tray menu and a profile created from the profile editor now act on the right controller when controllers were connected in another order

**Driver setup**
* Clicking Finished without installing anything, declining the administrator prompt or having no network no longer crashes the driver setup window
* The Xbox 360 controller link opens again

**Macros**
* The macro recorder no longer crashes when a mouse button is released outside the window, when a preset file cannot be read, or while recording controller input

## Version 4.2.3

**Controllers seen by games**
* New window in the Utils section of the Settings tab. It replaces the XInputChecker link, which pointed to a program DS4Windows does not ship and did nothing
* It shows the four Xbox controller slots the way games read them, and tells which one is the DS4Windows virtual controller and which controller feeds it, or that the slot belongs to another device (a real Xbox controller or another program's virtual controller)
* Buttons (Guide included), D-pad, triggers and sticks are shown live, with the device type and the battery level of wireless controllers
* Strong motor and Weak motor buttons make the slot vibrate for a moment, as a game would. For a DS4Windows virtual controller this tests the rumble all the way to your controller
* The window explains when DS4Windows is stopped or has no virtual Xbox 360 controller plugged in, and warns when a virtual controller is past the 4th slot, where games cannot see it

**Utils**
* The online test link is now named gamepad-tester.com, so it is clear that it opens a website, and it comes after Controllers seen by games

## Version 4.2.2

**Profiles**
* Duplicating a profile under its own name or under the name of another profile no longer crashes or overwrites that profile: the name is refused
* Importing a profile picked in the Profiles folder no longer crashes
* Cancelling a profile export no longer leaves the profile file locked, which made a later delete or rename crash
* A profile can no longer appear twice in the list (after an import, a duplicate, or a rename in the profile editor onto an existing profile, which also overwrote it). This made DS4Windows crash later, for example when choosing a profile for a controller
* Deleting or renaming a profile file used by another program no longer crashes: the error is written to the log

**Profile editor**
* Saving a "Load Profile" special action without choosing a profile no longer crashes, and the special action editor can still be saved after invalid input
* Right-clicking a button of the controller picture without hovering it first (touch, pen) no longer crashes
* Gyro calibration no longer crashes when no controller is connected
* Controller readout opens the right binding again for the touchpad and the sticks
* Exporting special actions no longer crashes when Actions.xml is missing or locked
* The rumble values of a macro step are shown correctly when the heavy rumble is below 100

**Auto Profiles**
* Adding programs from a folder such as Program Files or Steam no longer crashes on subfolders that cannot be read: they are skipped

**Stability**
* DS4Windows no longer crashes when Windows shuts down or the session ends while its elevated helper is running
* A profile with an invalid value no longer crashes DS4Windows when it is loaded: it is reported in the log
* Saving profiles or settings while another program holds the file (antivirus, cloud sync) no longer crashes DS4Windows: the error is written to the log
* An error while starting or stopping the service no longer crashes DS4Windows, and changing a profile from the tray menu while a controller disconnects no longer crashes either

## Version 4.2.1

**Updates**
* A "Check for updates now" button is in the Application section of the Settings tab, under the update interval. It works even when the automatic check is off
* Turning off "Check for updates at DS4Windows startup" keeps the interval, so it comes back when the check is turned on again. The interval starts at 1: the check box is what turns the automatic check off

**User interface**
* The Device Options window is organized in sections (Supported controllers, Log, Detected Controllers) with space between the options, and the options of the selected controller have more margin

## Version 4.2.0

**Drivers**
* The Settings tab shows the state of ViGEmBus and HidHide with a colored dot: grey when not installed, red when obsolete or not responding, orange when an update is available or several ViGEmBus buses are installed, green when up to date. The check runs when the Settings tab opens and after the driver setup
* The tooltip of each driver gives the loaded driver version, the installed package version, the latest known release and what to do to fix the state. When several ViGEmBus buses are installed, it explains how to remove the extra ones and an "Open Device Manager" link is shown
* The HidHide Configuration Client link is shown again with HidHide 1.5.x (its install path was read from an installer ID that changed)

**User interface**
* The Settings tab is organized in sections (Application, Controllers, Drivers, Interface, Utils, OSC, UDP Server, Advanced). A section is never split: only the number of columns follows the window width, and the page scrolls vertically
* The labels of the Settings tab are aligned with the check boxes

## Version 4.1.2

**Controller detection**
* A controller that cannot be read or opened no longer hides the other controllers. Supported controllers that cannot be opened are written to the log with the reason (for example "used by another application"), and each scan logs a one-line summary of what it found when the result changes
* Controllers that Windows lists but cannot use are repaired: a disabled device is enabled again and a device that failed to start is restarted, through the elevated helper when needed. Other Device Manager problems, and a Bluetooth controller connected without a HID device, are reported once in the log with what to do
* DS4Windows now rescans by itself while a supported controller is present but unused, instead of waiting for the next Windows device change. The delay grows from 5 seconds to 2 minutes while nothing changes
* A controller whose setup failed, or that got no free slot, is now released properly, so it is no longer refused as a duplicate when it reconnects until DS4Windows is restarted

**Startup and sleep**
* If ViGEmBus is missing or not ready when DS4Windows starts (Windows startup, resume from sleep, driver update), starting is retried with a growing delay instead of giving up
* Every wake up from sleep is now handled, not only the ones started by the user, and the Start button is enabled again if starting fails

**User interface**
* Controller Readings and the binding window stay readable in the dark theme (Input Delay, L2/R2 labels, highlighted keys, Default and Unbound buttons). The About link uses the theme accent
* Long tooltips wrap instead of spanning the whole screen
* The tooltips of the macro options and of the auto profile debug option are shown again, now with a French translation
* The Settings tab options whose effect is not obvious now have a tooltip, in English and French

**Fixes**
* Fixed a crash in the profile editor when a button of the controller picture was activated without hovering it first (keyboard, touch or UI Automation)
* The startup logs now show the correct Windows version and release ID, architecture, program path and HidHide version

## Version 4.1.1

**Controller detection**
* A controller left disabled in Windows (exclusive mode interrupted, or the re-enable step failed) is now enabled again by the next scan, so it is found again without a manual fix. The enable step is also retried up to three times

**Settings**
* App settings are saved when leaving the Settings tab, so they are no longer lost if DS4Windows is killed or closes abnormally
* The Hours/Days unit of "Check every" is now remembered, and values of 24 hours or more are no longer ignored

**System tray**
* A single left click on the tray icon opens the window, or minimizes it when it is already open
* "Open Program Folder" moved from the tray menu to the Utils group of the Settings tab

## Version 4.1.0

**Updates**
* Automatic update for copies installed with the setup program: accepting an update downloads the new installer from the release, checks its SHA-256 checksum against the release's SHA256SUMS.txt, then installs it silently and starts DS4Windows again. An all-users install in Program Files asks for administrator rights
* Portable copies (zip or folder), or a failed download, still open the release page, now with a message explaining why

## Version 4.0.0

First release of the Baba0bab fork, based on DS4Windows 3.9.9 by schmaldeo.

**Platform**
* Now targets .NET 10 (LTS). .NET 8 support ends on 2026-11-10
* Updated NLog 5.5.1, System.Management 10.0.13, TaskScheduler 2.12.2, WpfScreenHelper 2.1.1 and CsWin32 0.3.363

**User interface**
* Modernized theme (light and dark) with Windows 11 style controls: rounded corners, flat surfaces, accent states, thin scrollbars, underline tabs, card group boxes. Every window keeps the same layout
* The native title bar now follows the selected theme
* Start/Stop and Save use the accent button style
* Profile editor now shows the rainbow lightbar state when a profile is loaded
* Controller Readings refreshes on the UI thread and never waits on the input thread, so a busy interface can no longer stack up refreshes or stall a thread. It only redraws when a new report arrived (about 3x less CPU with the panel open)

**Controller connection (HID)**
* Fixed device handles never being closed, which leaked handles and could leave a controller locked in exclusive mode after a disconnect
* Fixed timed reads (Joy-Con, Switch Pro) leaving a pending request writing into freed memory. Timeouts are now reported as timeouts instead of read errors
* Reads no longer allocate a kernel event per report: 0 B allocated and about 3x less CPU per read
* Feature, serial and calibration reads no longer touch an already closed handle
* Fixed a crash when Windows returns a device description without a terminating null character

**Controller detection and hotplug**
* One faulty device no longer aborts the whole controller scan, and devices opened but not kept are closed
* Fixed a lost hotplug event when a controller was plugged in just as detection finished, and the hotplug worker now survives exceptions
* Joy-Con USB handshake can no longer spin forever and freeze detection when unplugged during init
* Joy-Con and Switch Pro now wait for the reply matching each subcommand, which fixes occasional wrong stick calibration
* Fixed an out-of-range slot at startup with more controllers than slots
* Stopping a controller now waits for its input thread to really exit
* No more bogus "read failure: 995" warning on an intentional stop

**Input processing**
* Rewrote the button debouncer: no per-report allocation, bounces filtered on both press and release, setting applied live, and disconnected controllers are no longer kept in memory

**Stability**
* An invalid UDP server address no longer crashes the app or blocks startup
* Errors during special actions no longer crash the app
* The "last update check" date is now stored culture-invariant (day and month were swapped on non-US systems)

**Updates**
* The update check now looks for releases of this fork instead of the discontinued upstream project. Accepting an update opens its release page; DS4Updater is no longer downloaded
* "Skip this version" is now honored by the automatic check at startup
* Releases ship an installer, a portable zip and SHA-256 checksums

**Tests and documentation**
* Fixed outdated test fixtures and added debouncer tests (16 of 16 tests pass)
* Added build and install guide (COMPIL.md) and a summary of the fixes (AMELIORATIONS.md)
