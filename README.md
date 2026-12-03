# TotK Recomp · Ability Wheel Mouse Fix

A Windows patch for keyboard and mouse players. Hold **Q** and move the mouse toward an ability at your own pace. When you stop moving, the arrow stays where you left it. You can keep the mouse cursor enabled for inventory and menus.

**[Download the Windows patcher (.zip)](https://github.com/Spawnshade/totk-qmenu-patch/releases/latest/download/QMenuPatch-Windows.zip)** · [View the C# source](QMenuPatch.cs)

**Quick install** — Close the game, extract the ZIP next to `totk.exe`, run `QMenuPatch.exe` once, then start `totk.exe` as usual.

**Tested on Windows x64** · TotK Recomp `0.5.1+889da4e7` · Game version `1.4.3`

## Before and after

| Before the patch | After the patch |
| --- | --- |
| ![Ability wheel arrow returning toward the center](media/before.gif) | ![Ability wheel arrow holding its position](media/after.gif) |

Watch the small arrow inside the wheel. Before the patch, it springs back even though the ability stays highlighted. After the patch, it holds its position when the mouse stops.

## Install

1. Close TotK Recomp and extract the ZIP into the folder containing `totk.exe`.
2. Run `QMenuPatch.exe` once. It saves a backup and prints its filename.
3. Start `totk.exe` as usual. In Controls, use **Direct** mouse mode and enable the menu cursor.

To check the fix, hold Q, slowly move toward an ability, then stop with Q still held. The arrow should stay in position. Open the inventory to check that the pointer is available there too.

## Compatibility and removal

Tested with Windows x64, TotK Recomp **0.5.1+889da4e7** and game **1.4.3**. The patcher uses the LLVM tool included at `build-kit/llvm/bin/llvm-objdump.exe`. It searches for the relevant input instructions and exits if it cannot identify them uniquely. Compatibility with later releases depends on their input code.

To undo the patch, close the game and restore the backup named by the patcher as `totk.exe`. Use the backup from the same build. If an update replaces the executable, test the wheel first and reapply only if needed.

## What changes

In the affected build, a slow swipe barely deflects the arrow and stopping the mouse recenters it, even while the selected ability stays highlighted. Disabling the menu cursor restores distance-based wheel input but also removes the inventory pointer.

In `poll_merged`, the L-button branch (Q by default) selects the existing ability-wheel input mode. A zero result from `menu_cursor_shortcut()` clears that selection. The patch changes five bytes to skip this check for the L branch. Other actions that use L may also be affected.

## Verify a release

The [release workflow](.github/workflows/release.yml) compiles `QMenuPatch.cs` on a GitHub-hosted Windows runner whenever the version in [VERSION](VERSION) changes on `main`. Each successful release includes a link to its build log, the source commit, the Windows ZIP and `SHA256SUMS.txt`.

Download the ZIP and checksum file from the **same release**. In the download folder, run:

```powershell
Get-FileHash .\QMenuPatch-Windows.zip -Algorithm SHA256
```

Compare the result with the ZIP entry in `SHA256SUMS.txt`. The second entry is for the extracted executable.

## Build from source

From the repository folder in Windows PowerShell, run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /out:QMenuPatch.exe QMenuPatch.cs
```

[MIT license](LICENSE)
