# Roadmap

Sticky McStickface logs you in to one model of old USB stick, using your own password, and puts a pile of them to use. It could grow in three directions:

- **Teaching:** big security and architecture ideas, small enough to hold. This is what the Learner's Edition is for.
- **Going deeper:** what would it take to make this trustworthy? Finding out is part of the fun.
- **Any drive:** pool what you have, survive the ones that fail, and reach the files from Windows or Linux.

**These are ideas, not promises.** There are no dates. Nothing here is built unless it says so. The order is a suggestion.

**This is an experiment for learning, not a security product.** Nothing below changes that by itself. [Known weaknesses](SECURITY.md) says why.

## Rules that stay the same

- **Never format, erase or repartition a drive to make it fit.** The app keeps its own files in its own folder, beside yours.
- **Never crack, guess or bypass a password.** Locked drives are opened with their owner's password, through their maker's own method.
- **No accounts, tracking or adverts**, and nothing is sent anywhere by itself.
- **Say plainly what isn't safe yet.** Pooling old drives is not a backup.
- **Every feature works in the simulation**, so anyone can try it and test it without special hardware.

## The teaching track: small enough to hold

**Where it stands in 0.8:** [sixteen labs](LABS.md) on the **Learn** tab, each with a guess, a short animation, something to try and a quick check. A guide ticks off your steps in simulation mode, and there are short quizzes to see what stuck.

- **Surprise failures:** a trainer sets a stick to fail, corrupt or go missing at a chosen moment.
- **A what-if planner:** choose K, N, places and chances, and see how likely you are to be locked out or robbed. It would include shared causes, such as one fire taking three sticks.
- **Role cards and surprises to print** for table-top exercises.
- **A side by side view** of a vault and an array when the same stick is lost.
- **More on hashing:** salts, slow password hashing, and building a hash tree.
- **More on keys:** certificates, and keys that a quantum computer couldn't break.
- **Narration in more languages.** The labs are read aloud in British English only.
- **More labs**, such as key rotation, supply chain checks, retention against legal hold, and data in different countries.

**What's hard:** staying honest. Every lab has to say where the small model stops matching the real thing.

**Good first step:** run a lab with someone and report where they got stuck. No code needed.

## Going deeper: what would trust take?

Each step here is worth doing for what it teaches, even if nobody ever relies on the result.

**Where it stands in 0.8:** vaults that need several people, key changes, and records that show tampering. Nothing has been independently reviewed. [Serious ideas, small sticks](SERIOUS-USES.md) explains what that means today.

### A. Make it checkable

- **Write down the vault format** well enough for someone else to write their own reader, with sample vaults and expected results.
- **A small separate reader** that opens a vault without this app, so nobody's files depend on one program.
- **Fuzz testing:** feed damaged and hostile files to everything that reads a vault, record or hunt.
- **A threat model:** who we protect against, and who we don't.
- **Independent review** of the encryption and key splitting. Until then, vaults stay labelled as unreviewed.

**Good first step:** the format description. It needs careful reading more than coding.

### B. Reminders and dates

Each vault or record would carry its own dates, and the app would show what is due.

- **Check:** every 3 months to begin with, and adjustable.
- **Refresh:** rewrite every piece on a schedule, because unpowered flash fades. It would also suggest retiring a stick based on its age, errors and health results, and never promise a lifetime from MTBF.
- **Retention:** keep until a date, then **ask someone to review it**. Nothing would ever be deleted by itself.
- **Legal hold:** who ordered it, why, and when it ends. While it's on, Edit, Change the key and Delete would be blocked in this app, and retention dates would wait. It couldn't stop someone using another program.
- **Escrow:** a new version is due, or a test build is overdue.
- **Calendar file:** export the dates, so a reminder arrives even if nobody opens the app.

**What's hard:** the app isn't always running, sticks are in different places, and a stick in a safe can't speak up. The dates have to be with the people, too. A hold must also cope with a stick that is failing, when preserving and repairing pull in opposite directions.

**Good first step:** work out what is due from a list of dates. It is plain logic, easy to test, and needs no sticks.

### C. Stronger records

- **Signed entries**, so each holder approves with their own key and roles such as supplier, customer and neutral party mean something.
- **Proof of time**, by sending only a record's fingerprint to a trusted timestamp service (RFC 3161) or OpenTimestamps, which uses a public blockchain. Optional, and off by default, because the app sends nothing by itself today.
- **Printable custody sheets** and bag labels.
- **No blockchain of our own.** A few known holders don't need a network. [Here is why](SERIOUS-USES.md#would-a-blockchain-be-better).

### D. Trustworthy releases

- **Sign the app**, so Windows can say who made it.
- **Build releases in public** on GitHub with [an attestation](https://docs.github.com/en/actions/concepts/security/artifact-attestations) showing which source they came from, and a list of components (SBOM).
- **Repeatable builds**, so others can confirm the download matches the source.

### E. What would certification take?

- **A choice of encryption.** Each vault already carries a format number. A second format could offer newer algorithms and move an old vault over with the same safe steps as **Change the key**. This should follow the review.
- **FIPS 140 mode.** .NET uses Windows' own encryption, which can be a [validated module](https://learn.microsoft.com/en-us/dotnet/standard/security/cross-platform-cryptography). That doesn't make this app validated. The key splitting is our own code and would need separate thought.
- **Which certificate, for whom?** Certification costs money and covers one exact version, so it needs a real user with a real requirement first. It isn't a goal today. Working through what it would need is a good exercise by itself.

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

## 8. Vaurays: a vault and an array in one

**What you'd get:** a big shared folder that keeps going when a stick fails, and stays shut until enough people bring their sticks.

**How it could work**
- Encrypt the whole array, and split its key the way a vault's is. Any 3 of 5 sticks could start it.
- Putting a vault's pieces inside one array wouldn't do it. They'd all be in one folder, so nobody would need anybody else.

**What's hard:** explaining two different numbers, how many sticks keep the files alive and how many people can open them. And while it runs, anyone at the PC can read it.

**Good first step:** try Linux's own `cryptsetup` on top of an array in WSL, and [tell us what happened](https://github.com/Miccy-D/sticky-mcstickface/issues/44).

## Making what's here stronger

These matter as much as anything new.

- **Reports from other DT5000 batches** and Windows versions.
- **Adding space to RAID 5 and 6 arrays.**
- **Changing which sticks a vault uses** without making it again.
- **Translations and accessibility testing**, including screen readers.

## Where help is needed

| If you know about | Start with |
| --- | --- |
| Cryptography | The format description, then reviewing `src/Core/Vault.cs` and `src/Core/Sharing.cs` |
| Escrow, records or law | Checking the escrow, retention and legal hold advice in [Serious ideas, small sticks](SERIOUS-USES.md) |
| Testing and fuzzing | Damaged vault and record files |
| Security or audit | Testing [Serious ideas, small sticks](SERIOUS-USES.md) against how your team works |
| Windows storage | The finder for ordinary drives, or the drive letter test |
| Linux RAID and LVM | `src/Core/array-helper.sh`, and layers for mixed sizes |
| C# and Avalonia | Password groups, or the game mode screen |
| Home servers | How the engine and its browser page should be split |
| Design or teaching | Running or writing [labs](LABS.md), hunt cards, the manual, and testing with people who aren't technical |
| None of these | Trying the simulation and reporting what confused you |

**How to join in:** read [How to help](CONTRIBUTING.md), then [open an issue](https://github.com/Miccy-D/sticky-mcstickface/issues) saying what you'd like to try, before you write much code. Small changes are easier to accept than big ones. Please don't upload a drive maker's files, or contribute code that came from decompiling them.
