# Releasing

Maintainer checklist to publish a new version. The built-in updater reads GitHub releases, so
the details below (tag, file names, checksums) are part of how updates work: follow them exactly.

- [Choose the version number](#choose-the-version-number)
- [Steps](#steps)
- [What the updater expects](#what-the-updater-expects)
- [Testing a release first](#testing-a-release-first)

## Choose the version number

DS4Windows follows [Semantic Versioning](https://semver.org/). List the changes since the last
tag with `git log --oneline v<last version>..HEAD`, then pick:

| Bump | When | Example |
|---|---|---|
| Patch `x.y.Z` | Bug fixes and small interface tweaks only | 4.2.1 → 4.2.2 |
| Minor `x.Y.0` | A new feature, without breaking existing settings | 4.1.2 → 4.2.0 |
| Major `X.0.0` | A change that breaks profiles or settings, or a platform change | 3.9.9 → 4.0.0 |

## Steps

Run everything from the root of the repository, on `master`, with a clean working tree. The
examples use 4.2.3: replace it with the new version number everywhere.

1. **Set the version** in `DS4Windows\DS4WinWPF.csproj`, in all three properties:

   ```xml
   <AssemblyVersion>4.2.3</AssemblyVersion>
   <FileVersion>4.2.3</FileVersion>
   <Version>4.2.3</Version>
   ```

2. **Update the changelog**: add a `## Version 4.2.3` section at the top of
   `DS4Windows\Changelog.md`. Write it in English, for users, grouped under bold headings such
   as `**Controller detection**`, `**User interface**` or `**Stability**`, like the previous
   versions.

3. **Build and test**:

   ```powershell
   dotnet build DS4Windows/DS4WinWPF.csproj -c Release -p:Platform=x64
   dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64
   ```

4. **Commit and push**:

   ```powershell
   git commit -am "Bump to 4.2.3"
   git push origin master
   ```

5. **Package** (see [Building from source](building.md#package-the-installer-and-the-portable-zip)):

   ```powershell
   powershell -ExecutionPolicy Bypass -File installer\build.ps1
   ```

6. **Write the release notes**: copy the new changelog section, without its `## Version` line,
   into a `notes.md` file outside the repository.

7. **Create the release** with its three files. The tag is created on `master`:

   ```powershell
   gh release create v4.2.3 --repo Baba0bab/DS4Windows --target master `
     --title "DS4Windows 4.2.3" --notes-file notes.md `
     installer/Output/DS4Windows_4.2.3_x64_Setup.exe `
     installer/Output/DS4Windows_4.2.3_x64.zip `
     installer/Output/SHA256SUMS.txt
   ```

8. **Check** that the new release is the one marked *Latest* and has its three files:

   ```powershell
   gh api repos/Baba0bab/DS4Windows/releases/latest --jq '.tag_name, .assets[].name'
   ```

## What the updater expects

- The tag is `v` followed by `X.Y.Z`, for example `v4.2.3`. The updater compares it with the
  running version.
- Only the release marked **Latest** is considered. Drafts and pre-releases are never offered.
- The release description is shown to users as the release notes in the update window.
- Installed copies download `DS4Windows_<version>_x64_Setup.exe` and refuse it unless its
  SHA-256 checksum is listed in the release's `SHA256SUMS.txt`. Keep the file names produced by
  `build.ps1` and always attach `SHA256SUMS.txt`.
- `ds4w.bat` downloads `DS4Windows_<version>_x64.zip`, so the zip must keep that name too.
- Copies built with `-SelfContained` look for `DS4Windows_<version>_x64_selfcontained_Setup.exe`.
  Attach it, and list it in `SHA256SUMS.txt`, only if someone uses that variant; otherwise they
  are sent to the release page.

## Testing a release first

Publish it with `--prerelease` added to `gh release create`. Pre-releases are never offered by
the updater, so you can download and test the files safely. When everything works, mark it as a
full release:

```powershell
gh release edit v4.2.3 --repo Baba0bab/DS4Windows --prerelease=false --latest
```
