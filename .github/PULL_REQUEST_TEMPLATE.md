## What does this change?

<!-- What changes for users, and why. Link the related issue: "Fixes #123". -->

## How was it tested?

<!-- Commands run, and for input/output/detection changes the controllers and connections used
     (for example "DualShock 4 v2 over Bluetooth, DualSense over USB"). -->

- [ ] `dotnet build DS4Windows/DS4WinWPF.csproj -c Release -p:Platform=x64` succeeds
- [ ] `dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64` passes
- [ ] Tested with a real controller (if the change touches controllers)

## Checklist

- [ ] The change is focused: no unrelated reformatting or file moves
- [ ] New user-visible text is in `Translations/Strings.resx`
- [ ] Profile format changes keep existing profiles working
- [ ] I have read [CONTRIBUTING.md](https://github.com/Baba0bab/DS4Windows/blob/master/CONTRIBUTING.md)
