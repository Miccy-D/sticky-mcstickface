# Privacy

Sticky McStickface has no accounts, analytics or advertising, and it sends nothing anywhere. It goes online only if you agree to **Add the RAID tool**, when Ubuntu downloads `mdadm` from its own package store.

It keeps these on your PC:
- Your shared stick password, in Windows Credential Manager (`StickyMcStickface/DT5000`).
- Settings: stick names, USB device IDs (which include serial numbers), failed-try counts and trusted software versions.
- An activity log.

Settings and the log are in `%LOCALAPPDATA%\StickyMcStickface`.

**Report a problem** saves one text file on your Desktop. As well as everything below, it includes the activity log, vault and array names, the name of your Linux system, and the names and sizes of files at the top level of your unlocked sticks. Nothing is sent.

**Save diagnostics** writes a file only where you choose. It lists connected USB drives and their serial numbers, and the paths of running Kingston programs, which can include your Windows user name. It never includes your password. Read it before posting it publicly.

To remove everything: click **Settings** > **Change password** > **Remove**, close the app, then delete that folder.

Vaults and treasure hunts are stored only on the sticks you choose, in a folder called `StickyVault`. The app keeps no copy of their keys. Opening a file from a vault's list makes a temporary copy in the `Opened` folder beside the settings, deleted when the vault is no longer available or the app closes or next starts. Vault names and results appear in the activity log, along with the folder you restored to. The last health-check result for each stick is saved with its settings.

Arrays are stored in a folder called `StickyArray` on each stick. The array's name, type and size are readable by anyone who can open the stick, and its files are not encrypted beyond the stick's own protection. While an array runs, Linux can keep parts of its files in memory.
