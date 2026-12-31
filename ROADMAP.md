# Roadmap

Sticky McStickface logs you in to one model of old USB stick, using your own password, and puts a pile of them to use. It could grow into a tool that does the same for almost any drive: pool what you have, survive the ones that fail, and reach the files from Windows or Linux.

**These are ideas, not promises.** There are no dates. Nothing here is built unless it says so. The order is a suggestion, because each stage makes the next one easier.

## Rules that stay the same

- **Never format, erase or repartition a drive to make it fit.** The app keeps its own files in its own folder, beside yours.
- **Never crack, guess or bypass a password.** Locked drives are opened with their owner's password, through their maker's own method.
- **No accounts, tracking or adverts**, and nothing is sent anywhere by itself.
- **Say plainly what isn't safe yet.** Pooling old drives is not a backup.
- **Every feature works in the demo**, so anyone can try it and test it without special hardware.

## 1. Any USB drive

**What you'd get:** plug in any memory stick, card or portable disk and use it for vaults, arrays, hunts and health checks.

**How it could work**
- Vaults and arrays already use ordinary files in a folder, so most of that code doesn't care what the drive is. `Place` in the code is just a name, a path and some free space.
- `StickScanner` looks only for a DT5000. It would become one of several kinds of finder: DT5000, ordinary USB drive, network folder.
- Ordinary drives need no unlocking and use **one** drive letter. A DT5000 uses two, because part of it pretends to be a CD drive.
- A drive would be used only after you choose **Use this drive**, so the app never touches a disk just because it was plugged in.

**What's hard:** recognising the same drive again when cheap sticks have no serial number, or share one. A small identity file in the app's folder would probably do it.

**Good first step:** a finder for ordinary USB drives, with vaults only.

## 2. Other locked drives

**What you'd get:** other encrypted sticks and BitLocker drives unlocking by themselves too, each with its own saved password.

**How it could work**
- `IUnlocker` already separates "how to unlock" from everything else. Each make would be its own small add-in, with the same safety rules: check the maker's software is genuine, try once, stop after a failure.
- The app has one shared password today. It would need groups, such as "work sticks" and "hunt sticks".

**What's hard:** each make needs someone who owns one, and a wrong try can count towards a lockout. A new add-in should be tested against a practice window first, as `mock` does for Kingston.

## 3. More drives than letters

**What you'd get:** 16 or more sticks on one hub.

**How it could work**
- Windows stops at 26 letters. A DT5000 might only need its second letter while it unlocks, so the app could hand it back afterwards.
- Windows can also show a drive as a folder instead of a letter, but this has conditions and may not suit every stick.

**What's hard:** nobody has checked whether a DT5000 stays unlocked when its second letter goes, and changing letters probably needs administrator rights.

**Good first step:** a one-stick test of handing back the letter.

## 4. Mixed sizes and mixed drives

**What you'd get:** one pool from a 2 GB stick, a 64 GB stick and an old laptop disk, without wasting most of the big ones.

**How it could work**
- RAID uses the same amount from every member, so the smallest sets the limit. The usual answer is layers: one array across every drive, a second across those with room left, and so on, joined into one space with Linux's LVM.
- The app already makes one file per stick, so layers would mean several files per stick, not new partitions.
- Before you agree, it should show the space you get, the space left unused, and exactly which drives you can afford to lose.

**What's hard:** a slow stick slows the whole pool, and two pieces of one layer must never share a drive. Adding space to a RAID 5 or 6 array moves all of its data, so it must be able to survive a power cut halfway.

**Good first step:** a planner that takes a list of drive sizes and returns the layers. It is plain arithmetic, easy to test, and needs no drives.

## 5. Network drives

**What you'd get:** a piece of a vault on a NAS or another PC, so one fire or theft can't take everything.

**How it could work**
- **Vaults first.** They are written once and read rarely, so a shared folder suits them well. The server sees only its encrypted piece.
- **Arrays later, and with care.** Linux expects array members to answer quickly. A Wi-Fi dropout looks like a dead drive and could start a long rebuild. Network block devices, such as iSCSI or NBD, may suit this better than files in a share.

**Good first step:** let a vault use a folder you choose, as well as a stick.

## 6. Hunts and party games

**What you'd get:** a page of games for one USB port or a hub full of sticks.

- **Hunt kit:** printable clue cards, a checklist, and a game mode that hides everything except the hunt. The safety advice is already in Help, under **Treasure hunts**.
- **Traitor:** some sticks are duds. Work out whose to trust before the guesses run out.
- **Hot stick:** a stick is called out and its owner has to pull it before the timer ends.
- **Stick Jenga:** take turns pulling sticks from a running array. Whoever stops it loses. You can play this today with an array that holds nothing important.

**Good first step:** a game mode screen, or a design for the clue cards. Neither needs storage knowledge.

## 7. A storage controller for home

**What you'd get:** old drives in a hub on a small Linux box, managed from a browser, with one shared folder that Windows, Linux, Macs and phones can open. The same drives could be moved to a Windows PC and still open there.

**How it could work, in stages**
1. **Share a running array** from the Windows app with other devices at home. Off by default, with its own password.
2. **Split the app in two:** an engine that looks after drives, and a window that talks to it. The code in `src/Core` has no Windows screens in it, which is a start.
3. **Run the engine on Linux by itself**, for example on a Raspberry Pi. The arrays already use Linux's own `mdadm`, so WSL would no longer be needed.
4. **Add a browser page** to manage it, with alerts when a drive is failing.
5. **Move freely between the two.** An array made on Windows is already a Linux array inside ordinary files. Opening it on either side should be one click.

**What's hard**
- It must start by itself after a power cut and never guess when pieces disagree.
- A device on a network needs proper sign-in, encryption, updates and a security review. That is a much bigger duty than an app on one PC.
- USB hubs share one connection and can drop every drive at once. This suits an archive or a media shelf, not anything that has to stay up.
- Good NAS systems already exist. This one is worth building only if it stays easier to use, and better with odd, old and mismatched drives.

## Making what's here stronger

These matter as much as anything new.

- **An independent review of the vault encryption.** The format is described in `src/Core/Vault.cs`. Until this happens, vaults stay labelled as unreviewed.
- **A choice of encryption for vaults.** Each vault already carries a format number. A second format could offer newer algorithms, and move an old vault over with the same safe steps as **Change the key**. This should follow the review, not come before it.
- **Better tools for shared control:** named holders, a printable custody record, reminders to test a vault, and a log that shows if it has been changed. [Serious uses](SERIOUS-USES.md) explains why.
- **Reports from other DT5000 batches** and Windows versions.
- **Signing the app**, so Windows stops warning about it.
- **Adding space to RAID 5 and 6 arrays.**
- **Changing which sticks a vault uses** without making it again.
- **Translations and accessibility testing**, including screen readers.

## Where help is needed

| If you know about | Start with |
| --- | --- |
| Cryptography | Reviewing `src/Core/Vault.cs` and `src/Core/Sharing.cs` |
| Security or audit | Testing [Serious uses](SERIOUS-USES.md) against how your team works |
| Windows storage | The finder for ordinary drives, or the drive letter test |
| Linux RAID and LVM | `src/Core/array-helper.sh`, and layers for mixed sizes |
| C# and Avalonia | Password groups, or the game mode screen |
| Home servers | How the engine and its browser page should be split |
| Design or teaching | Hunt cards, the manual, and testing with people who aren't technical |
| None of these | Trying the demo and reporting what confused you |

**How to join in:** [open an issue](https://github.com/Miccy-D/sticky-mcstickface/issues) saying what you'd like to try, before you write much code. Small changes are easier to accept than big ones. Please don't upload a drive maker's files, or contribute code that came from decompiling them.
