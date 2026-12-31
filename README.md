# Sticky McStickface

Unlocks Kingston DataTraveler 5000 (DT5000) USB sticks automatically when you plug them in, so old encrypted sticks stay useful. It can also scatter an encrypted vault across several sticks, join sticks into a RAID array or spanned volume, run a treasure hunt, and check stick health. Windows 10 or 11, 64-bit.

**Unofficial.** Not made, endorsed or supported by Kingston or SPYRUS. Kingston and DataTraveler are trademarks of their owner. No Kingston files are included; the app uses the software already on each stick.

## Download and unblock

1. **[Download the latest version](https://github.com/Miccy-D/sticky-mcstickface/releases/latest)**.
2. **Unblock the zip before you extract it.** Right-click it, choose **Properties**, tick **Unblock** at the bottom of the **General** tab, then click **OK**. If there is no Unblock box, carry on.
3. Right-click the zip, choose **Extract All**, and run the app from the new folder.

Windows marks files that come from the internet, and may refuse to extract this one until you do step 2. The app isn't signed, so Windows can't tell you who made it. Only unblock a copy you downloaded from this page.

Already extracted it and Windows says it protected your PC? Click **More info**, then **Run anyway**.

![The Sticks page, showing which sticks are unlocked, which need attention and which are in use by an array](manual/sticks-in-use.png)

| A vault split across five sticks | An array rebuilding after a stick came back |
| --- | --- |
| ![The Vaults page: any 3 of 5 sticks open this vault](manual/vaults.png) | ![The Arrays page: one stick is being rebuilt from the others](manual/array-rebuild.png) |

These pictures show the built-in demo.

## No DT5000? Try the demo
Unblock and extract the zip as above, then double-click **Try the demo**. You get nine simulated sticks, one of them brand new. A few refuse to unlock on purpose, to show what that looks like.
- **Vaults and treasure hunts** use the real encryption and splitting, on sample files in a temporary folder.
- **Arrays** are only acted out: no Linux is used and there is no folder to open.
- **Health checks** test your PC's own disk, so their speeds mean nothing.

The temporary folder is deleted when you close the demo.

## What you need
- Windows 10 or 11, 64-bit. Nothing else to install: .NET is built in and no administrator rights are needed.
- Two free drive letters for each stick.
- For arrays only: WSL (Linux on Windows) with a Linux system such as Ubuntu, plus its `mdadm` tool. Everything else works without them.

Click **Settings** > **Check this PC** to see what you have and get the exact command for anything missing. The Arrays page can add `mdadm` for you.

Click **Help**, or press F1, for the illustrated manual. It is built in and works offline.

## Before you use it
- **You need the stick's password.** This app cannot recover, guess or bypass one.
- **It trades security for convenience.** Anyone using your unlocked Windows account can open your sticks. Don't use it where the encryption has to protect data from people with access to your PC.
- **Wrong passwords can cost you your data.** A DT5000 locks after 10 failures and must be formatted. Keep a backup.
- **It is early software.** So far it has been used with one batch of 2 GB sticks on one PC.

## How it works
It opens Kingston's own login window, fills in your saved password and presses Login once.
- One password try per insert. If Kingston's window never opens, the app restarts the stick's Kingston program once and waits again, before any password is entered.
- A failed or unconfirmed try pauses that stick, even after re-plugging or a restart.
- After 5 failures it will not submit again until you log in through Kingston's window. Only its own tries are counted.
- The password is entered only if the stick's software matches a known version, or you choose to trust it.

**New sticks** need Kingston's setup window finished once. If you agree, the app does it for you: it accepts Kingston's licence on your behalf, enters your shared password, leaves the contact details blank and sets a fixed password reminder.
- It acts only on setup pages it recognises, from Kingston software it knows. At anything else, it stops and leaves the window to you.
- It never sets up a stick it has unlocked before.
- So far this has been tested on a copy of Kingston's setup window, built from its page layouts, not on a real new stick.

It cannot remove the encryption or the CD partition. See [PRIVACY.md](PRIVACY.md) for what is stored.

## Scattered vaults
Files are encrypted, then the data and key are split so that, for example, any 3 of 5 sticks open them. You choose the numbers, from 2 to 16 sticks.
- **Keep another copy.** This is new and has not been independently reviewed. Don't make a vault your only copy of anything.
- **There is no recovery.** With too few pieces, nobody can open it.
- **Open** lists the files and folders inside once enough sticks are present. It restores nothing, isn't logged, and closes if too many sticks are removed.
- Click a file in that list to open it. The app makes a temporary, read-only copy in `%LOCALAPPDATA%\StickyMcStickface\Opened`, and deletes it when too few sticks are left or the app closes. If another program still has it open, it goes the next time the app starts. Changes are not saved back. Deleted copies may be recoverable from your PC's disk with special tools. Programs and scripts can't be opened this way.
- **Delete this vault** only reaches sticks that are plugged in. **Delete all** on the Vaults page leaves arrays, treasure hunts and your other files alone.
- You can't restore to one of the vault's own sticks, because that would leave readable copies there.
- **Save copies to this PC** puts everything in a new folder. Those copies are not encrypted.
- The vault's name, size and piece numbers are visible to anyone who can open one stick. File names and contents are not.
- **Edit** adds, removes, replaces and moves files, by button or drag and drop. All the vault's sticks must be plugged in. Changes can be undone until you save, and you are warned before anything is lost for good.
- Saving writes a complete new version with a new key, checks it, then deletes the old one. Each stick needs room for both. If saving is interrupted before the check, the old version still opens.
- Removed files are deleted, not wiped, so recovery tools might bring them back for someone with enough of the sticks.
- "Check and repair" mends damaged pieces. "Replace a lost piece" rebuilds one on another stick, but the lost stick still counts as a piece if found. If that worries you, make a new vault and delete the old pieces.
- The encryption is AES-256-GCM, the key split is Shamir's scheme, and the data split is Reed-Solomon. The format is described in `src/Core/Vault.cs`.

## Arrays
Each stick holds one large file in a folder called `StickyArray`. Linux joins those files with its standard `mdadm` software and shows the result as a folder in File Explorer. No stick is formatted, and vaults and other files can stay on the same sticks.
- **It is an experiment.** Keep another copy of anything you store. On real DT5000 sticks through WSL, a four-stick RAID 6 array has been made, checked, run with one stick pulled out, and rebuilt when it came back. In version 0.5 a returned stick has unlocked and been rebuilt without help.
- Choose RAID 5, RAID 1, RAID 6, RAID 0 or a spanned volume (JBOD). The last two lose everything if one stick is lost.
- **Click Stop array before unplugging its sticks.** With RAID 5, 1 or 6 you can pull a stick out for fun. It rejoins and is rebuilt when it comes back.
- A running array also gets its own drive letter if Windows allows it, so **This PC** shows its size and free space. The app tries this each time an array starts, and removes the letter when it stops. If Windows won't do it, the array stays a folder and the app shows its space.
- **Replace a lost stick** in RAID 5, 1 or 6 with another. The app offers this when you plug in a brand new one, and can do it without asking if you turn that on. If the old stick comes back, it can be a spare, one more copy in a mirror, or cleared.
- Closing the app stops its arrays first, then closes. They don't start by themselves.
- Files in an array are protected only by each stick's own password. Use a vault for secrets.
- The app runs its helper, `src/Core/array-helper.sh`, as Linux's root user inside WSL. It needs no Windows administrator rights.

## Treasure hunts
A secret message is split the same way, with a clue on each stick. Clues are readable as soon as a stick is unlocked. Finds are remembered until the app closes, so players need only one USB port. The PC used needs this app and the sticks' password.

**Don't play on your everyday PC.** Use a blank one set up just for the game, and give the hunt its own password. Help > **Treasure hunts** covers this, protecting the sticks and choosing hiding places.

## Health checks
These write test data to free space, read it back from the stick itself, then delete it. Your files are not touched. A pass means no fault was found today, not that the stick will last. Each full check uses a little of the stick's life.

## Build and test
Needs the .NET 10 SDK.

    dotnet run --project tests
    dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true

`manual/pictures.sh` retakes the manual's pictures from the demo. `tests/arrays` runs real RAID tests and needs a spare Linux machine: read the note at the top first. `tests/windows` checks the login and setup steps against the mock Kingston window in `mock`. `tests/drives` checks array drive letters on real Windows with WSL.

## Where this could go
Today the app is for one model of stick. The idea is bigger: give old drives of any make a second life, and make a pile of them more dependable together than apart.
- **Any USB drive**, encrypted or not, in mixed makes and sizes.
- **Network drives** alongside USB ones.
- **Treasure hunts and party games** for a hub full of sticks.
- **A storage controller for home**, sharing one pool with Windows and Linux.

None of this exists yet, and it is more than one person can build. **[The roadmap](ROADMAP.md)** explains how each part could work, what is hard about it, and good places to start.

## Contributing
**Help is wanted**, especially from people who know Windows storage, Linux RAID, cryptography or home servers. You don't need a DT5000: the demo and most tests run without one. Pick something from [the roadmap](ROADMAP.md) and open an issue to talk it through before you write much code.

Reports from other DT5000 batches are welcome. **Report a problem** on the Health page fills in a GitHub issue for you, with names, serial numbers and file paths taken out. You see it all first, and nothing is posted until you click Create on GitHub.

Please don't upload Kingston's files or contribute code derived from decompiling them.

## Licence
Created by Miccy D with AI assistance. [MIT](LICENSE). See also [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
