<p align="center"><img src="docs/art/banner.gif" alt="Sticky McStickface: Learner's Edition. Security ideas made fun. An experiment, not a security product." width="100%"></p>

<p align="center">
<a href="https://github.com/Miccy-D/sticky-mcstickface/releases/latest"><img src="https://img.shields.io/github/v/release/Miccy-D/sticky-mcstickface?style=for-the-badge&label=download&color=4CCB8F&labelColor=14181E" alt="Download the latest release"></a>
<img src="https://img.shields.io/badge/Windows-10_and_11-5AB4FF?style=for-the-badge&labelColor=14181E" alt="Windows 10 and 11">
<a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-A98BFF?style=for-the-badge&labelColor=14181E" alt="MIT licence"></a>
<a href="ROADMAP.md"><img src="https://img.shields.io/badge/help-wanted-F2B84B?style=for-the-badge&labelColor=14181E" alt="Help wanted"></a>
</p>

# Sticky McStickface: Learner's Edition

**Security ideas made fun, with a pile of old USB sticks.** Split a secret so no one person can open it. Pull a stick out and watch what survives. Rewrite history and get caught.

Made by Miccy D, an educator, to teach with. [The story behind it](#why-does-this-exist).

> **This is a fun experiment, not a security product.** It hasn't been independently reviewed or certified, and it isn't meant for real secrets or for work. It's for learning, tinkering and arguing about. **[Here's what we already know is wrong with it](SECURITY.md). Please try to break it.**

It's a Windows app that gives old Kingston DataTraveler 5000 (DT5000) USB sticks new things to do. When you plug one in, **it logs you in with your own password**, so you don't have to type it every time. Then you can put a whole pile of them to work.

> **You need the stick's password.** The app fills in Kingston's own login window, just as you would. It can't recover, guess or bypass a password, and it doesn't break or weaken the stick's encryption.

**Unofficial.** Not made, endorsed or supported by Kingston or SPYRUS. Kingston and DataTraveler are trademarks of their owner. No Kingston files are included; the app uses the software already on each stick.

## What it does

<table>
<tr>
<td width="50%" valign="top"><a href="#scattered-vaults"><img src="docs/art/vaults.png" alt="Vaults: split secrets across sticks" width="100%"></a><br>Encrypt your files and scatter them, so that any 3 of 5 sticks open them and one alone shows nothing.</td>
<td width="50%" valign="top"><a href="#arrays"><img src="docs/art/arrays.png" alt="Arrays: many sticks, one big folder" width="100%"></a><br>Join sticks with RAID or a spanned volume. Pull one out, plug it back in and watch it rebuild.</td>
</tr>
<tr>
<td width="50%" valign="top"><a href="#treasure-hunts"><img src="docs/art/hunts.png" alt="Treasure hunts: a secret in pieces, with clues" width="100%"></a><br>Hide sticks with a clue on each. Find enough of them to read the secret message.</td>
<td width="50%" valign="top"><a href="#health-checks"><img src="docs/art/health.png" alt="Health checks: find out which ones to trust" width="100%"></a><br>Test old sticks before you rely on them, without touching your files.</td>
</tr>
</table>

![The Sticks page, showing which sticks are ready, which need attention and which are in use by an array](manual/sticks-in-use.png)

**[Read the illustrated manual](manual/manual.md)**, or press F1 in the app. These pictures were taken in the simulation, with its banner hidden.

## Learn with it

**Security ideas are easier to grasp when you can pull a stick out and watch what happens.** [The labs](LABS.md) turn the free simulation into hands-on exercises for security and enterprise architecture: hashing, encryption, key pairs, zero-knowledge proof, multi-factor sign-in, a tiny blockchain, quorums, leavers, tampering, RAID failures, a 2am emergency role-play and more. Each one shows how the idea works at full scale, and where the small model stops being true.

**Open the Learn tab and pick a lab.** Each takes about 5 to 30 minutes, in five short steps: guess, watch a short animation that's read aloud, try it, check yourself, and see how it works at full scale.

![The Learn tab: every lab as a card, grouped by topic](manual/learn.png)

Eight labs have a working example inside. For the ones with sticks, a guide stays on screen in simulation mode, points at the right button and ticks off each step as you do it. No sticks needed.

**Small sticks, big ideas.** Each lab ends with the full-size version. Pulling a disk out of an array leads to [how sharding, CDNs and cloud storage work](SERIOUS-USES.md#from-raid-to-the-cloud).

**Then see what stuck.** [Quick quizzes](QUIZ.md) ask five questions at a time and explain every answer. The app remembers how far you got in each lab, and brings back the questions you missed. That stays on your PC.

![A guide at the bottom of the window ticks off a step in the Quorum lab](manual/learn-guide.png)

## Why does this exist?

I'd bought a job lot of these 2 GB sticks cheaply at an auction. Then I found there was no easy way to remove the software that came on them, or to join them together into something bigger.

I knew Windows had its limits here and Linux didn't. WSL, which runs Linux inside Windows, solved part of the problem, because it could build RAID volumes out of them.

It was also the Christmas holidays, 2026. I was bored, and I had some Perplexity usage left. It would have been rude not to.

I couldn't think of a name, so I gave it a code name, Sticky McStickface, which... er... well, stuck.

The learning part came later. I'm an educator, and I could see how a pile of old USB sticks might explain a few ideas from my industry better than a slide can.

And here you have it.

**Miccy D**

## Why USB sticks, in 2027?

Because you can hold them. A cloud setting is hard to picture, but anyone can see that three of five people need to turn up with a stick.

- **Unplugged means offline.** Ransomware can't reach a stick in a drawer. The UK's NCSC still advises [an offline backup, kept separately](https://www.ncsc.gov.uk/guidance/mitigating-malware-and-ransomware-attacks).
- **They fit in a real safe**, in an envelope, or in different towns. Physical security is part of security, and it's easy to forget when everything is online.
- **You can give one away.** Handing someone a stick makes sharing control real.
- **They fail.** So you get to practise losing one, replacing one and noticing late.
- **They're cheap, and these already exist.** Better a second life than landfill.

**The other side:** USB sticks are also a well-known way for malware [to reach computers that aren't on a network](https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.1334.pdf). A stick stops being offline the moment you plug it in, and flash fades in a drawer. For real archives and backups, use storage made for the job. The [Mind the gap](LABS.md#16-mind-the-gap) lab argues both sides.

## Download and unblock

1. **[Download the latest version](https://github.com/Miccy-D/sticky-mcstickface/releases/latest)**.
2. **Unblock the zip before you extract it.** Right-click it, choose **Properties**, tick **Unblock** at the bottom of the **General** tab, then click **OK**. If there is no Unblock box, carry on.
3. Right-click the zip, choose **Extract All**, and run the app from the new folder.

Windows marks files that come from the internet, and may refuse to extract this one until you do step 2. The app isn't signed, so Windows can't tell you who made it. Only unblock a copy you downloaded from this page.

Already extracted it and Windows says it protected your PC? Click **More info**, then **Run anyway**.

## Showing a group? Use the switches

Click **Stick switches** to take a real stick away without touching it, and bring it back the same way. The app acts as if you'd pulled it out, so the vault or array on the projector reacts. It isn't an eject: the stick stays plugged in and unlocked.

## No DT5000? Use simulation mode

![Simulation mode: a glowing edge, a banner, and a row of pretend sticks to unplug](manual/simulation.png)

**Everything in simulation mode is pretend, and it looks like it:** the window glows and says **SIMULATION MODE** at the top. It has no access to your real sticks. Click a pretend stick to unplug it, and click again to plug it back in.

Unblock and extract the zip as above, then double-click **Try the simulation**. Or click **Simulation** in the app. You get nine simulated sticks, one of them brand new. A few refuse to unlock on purpose, to show what that looks like.
- **Vaults and treasure hunts** use the real encryption and splitting, on sample files in a temporary folder.
- **Arrays** are only acted out: no Linux is used and there is no folder to open.
- **Health checks** test your PC's own disk, so their speeds mean nothing.

The temporary folder is deleted when you leave the simulation.

## What you need
- Windows 10 or 11, 64-bit. Nothing else to install: .NET is built in and no administrator rights are needed.
- Two free drive letters for each stick.
- For arrays only: WSL (Linux on Windows) with a Linux system such as Ubuntu, plus its `mdadm` tool. Everything else works without them.

Click **Settings** > **Check this PC** to see what you have and get the exact command for anything missing. The Arrays page can add `mdadm` for you.

## Before you use it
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
- It has been tested on a copy of Kingston's setup window, and has set up a real new stick.

It cannot remove the encryption or the CD partition. See [PRIVACY.md](PRIVACY.md) for what is stored.

## Scattered vaults
Files are encrypted, then the data and key are split so that, for example, any 3 of 5 sticks open them. You choose the numbers, from 2 to 16 sticks.

![A vault that needs any 3 of its 4 sticks. With all 4 or 3 here, it opens. With 2 originals and 2 new sticks, it won't. Swapping one stick at a time works.](manual/vault-pieces.png)

**Swap sticks one at a time.** New sticks hold no part of a vault until the app rebuilds a piece on them, and it can only do that while enough of the others are plugged in. The app warns you when you unplug a stick that matters, and shows what to do.

> **Keep another copy.** This is new and has not been independently reviewed. With too few pieces, nobody can open a vault, so don't make it your only copy of anything.

![A vault with no stick to spare, and what to do about it](manual/vault-edge.png)

<details>
<summary><b>More about vaults</b></summary>

- **Open** lists the files and folders inside once enough sticks are present. It restores nothing, isn't logged, and closes if too many sticks are removed.
- Click a file in that list to open it. The app makes a temporary, read-only copy in `%LOCALAPPDATA%\StickyMcStickface\Opened`, and deletes it when too few sticks are left or the app closes. If another program still has it open, it goes the next time the app starts. Changes are not saved back. Deleted copies may be recoverable from your PC's disk with special tools. Programs and scripts can't be opened this way.
- **Delete this vault** only reaches sticks that are plugged in. **Delete all** on the Vaults page leaves arrays, treasure hunts and your other files alone.
- You can't restore to one of the vault's own sticks, because that would leave readable copies there.
- **Save copies to this PC** puts everything in a new folder. Those copies are not encrypted.
- The vault's name, size and piece numbers are visible to anyone who can open one stick. File names and contents are not.
- **Edit** adds, removes, replaces and moves files, by button or drag and drop. All the vault's sticks must be plugged in. Changes can be undone until you save, and you are warned before anything is lost for good.
- Saving writes a complete new version with a new key, checks it, then deletes the old one. Each stick needs room for both. If saving is interrupted before the check, the old version still opens.
- Removed files are deleted, not wiped, so recovery tools might bring them back for someone with enough of the sticks.
- "Check and repair" mends damaged pieces. **Replace missing stick** rebuilds a piece on another stick, but the lost stick still counts as a piece if found. If it comes back, **Remove extra piece** deletes one of the two. If it doesn't, **Change the key** makes a new version that old pieces can't be used with.
- The encryption is AES-256-GCM, the key split is Shamir's scheme, and the data split is Reed-Solomon. The format is described in `src/Core/Vault.cs`.

</details>

## Arrays
Each stick holds one large file in a folder called `StickyArray`. Linux joins those files with its standard `mdadm` software and shows the result as a folder in File Explorer. No stick is formatted, and vaults and other files can stay on the same sticks.

![The Arrays page: one stick is being rebuilt from the others](manual/array-rebuild.png)

- **It is an experiment.** Keep another copy of anything you store. On real DT5000 sticks through WSL, a four-stick RAID 6 array has been made, checked, run with one stick pulled out, and rebuilt when it came back. In version 0.6 a brand new stick was set up and took over from a missing one without help.
- Choose RAID 5, RAID 1, RAID 6, RAID 0 or a spanned volume (JBOD). The last two lose everything if one stick is lost.

<details>
<summary><b>More about arrays</b></summary>

- **Click Stop array before unplugging its sticks.** With RAID 5, 1 or 6 you can pull a stick out for fun. It rejoins and is rebuilt when it comes back.
- A running array also gets its own drive letter if Windows allows it, so **This PC** shows its size and free space. The app tries this each time an array starts, and removes the letter when it stops. If Windows won't do it, the array stays a folder and the app shows its space.
- **Replace a lost stick** in RAID 5, 1 or 6 with another. The app offers this when you plug in a brand new one, and can do it without asking if you turn that on. If the old stick comes back, it can be a spare, one more copy in a mirror, or cleared.
- Closing the app stops its arrays first, then closes. They don't start by themselves.
- Files in an array are protected only by each stick's own password. Use a vault for secrets.
- The app runs its helper, `src/Core/array-helper.sh`, as Linux's root user inside WSL. It needs no Windows administrator rights.

</details>

## Not just for games

<a href="SERIOUS-USES.md"><img src="docs/art/serious.png" alt="Serious ideas, small sticks. No one person holds the key." width="100%"></a>

A vault makes sure **no one person can open a secret alone, and no one lost stick can destroy it**. At full scale, organisations use that idea for the jobs below. Here you can try each one in miniature:
- **Break-glass access:** an emergency admin password that any 3 of 5 people can reach together, and any 2 can't.
- **Recovery keys:** an offline copy with no single point of failure.
- **Separation of duties:** two or three person control, using nothing but sticks and separate safes.
- **Code escrow:** a backup copy of source code that supplier, customer and a neutral party can only open two at a time.
- **Provenance and custody:** a record of what went in and who has held it, which shows if anyone changes it later.
- **Changing keys:** one click writes a new version, so pieces on lost sticks stop counting towards it.

Use made-up secrets, and proven products for real ones. **[Serious ideas, small sticks](SERIOUS-USES.md)** covers choosing numbers, setting up a kit, how often to refresh old sticks, and the limits.

![A record of a vault. All five sticks agree with it.](manual/record.png)

## Treasure hunts
A secret message is split the same way, with a clue on each stick. Clues are readable as soon as a stick is unlocked. Finds are remembered until the app closes, so players need only one USB port. The PC used needs this app and the sticks' password.

**Don't play on your everyday PC.** Use a blank one set up just for the game, and give the hunt its own password. Help > **Treasure hunts** covers this, protecting the sticks and choosing hiding places.

![Clues appear as sticks are found](manual/hunt.png)

## Health checks
These write test data to free space, read it back from the stick itself, then delete it. Your files are not touched. A pass means no fault was found today, not that the stick will last. Each full check uses a little of the stick's life.

## Where this could go

<a href="ROADMAP.md"><img src="docs/art/roadmap.png" alt="Where could this go? Any drive. Any mix. Help build it." width="100%"></a>

Today the app is for one model of stick. The idea is bigger: give old drives of any make a second life, and make a pile of them more dependable together than apart.
- **Going deeper:** an independent review, signed records, and reminders to check, refresh, keep or delete.
- **A teaching mode**, with guided labs and surprise failures.
- **Any USB drive**, encrypted or not, in mixed makes and sizes.
- **Network drives** alongside USB ones.
- **Treasure hunts and party games** for a hub full of sticks.
- **A storage controller for home**, sharing one pool with Windows and Linux.

None of this exists yet, and it is more than one person can build. **[The roadmap](ROADMAP.md)** explains how each part could work, what is hard about it, and good places to start.

## Contributing
**Help is wanted**, especially from people who know Windows storage, Linux RAID, cryptography or home servers. You don't need a DT5000: the simulation and most tests run without one, and one or two helpers may be able to borrow some. [How to help](CONTRIBUTING.md) explains, with safety advice. Pick something from [the roadmap](ROADMAP.md) and open an issue to talk it through before you write much code.

Reports from other DT5000 batches are welcome. **Report a problem** on the Health page fills in a GitHub issue for you, with names, serial numbers and file paths taken out. You see it all first, and nothing is posted until you click Create on GitHub.

Please don't upload Kingston's files or contribute code derived from decompiling them.

<details>
<summary><b>Build and test</b></summary>

Needs the .NET 10 SDK.

    dotnet run --project tests
    dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true

`manual/pictures.sh` retakes the manual's pictures from the simulation. `tests/arrays` runs real RAID tests and needs a spare Linux machine: read the note at the top first. `tests/windows` checks the login and setup steps against the mock Kingston window in `mock`. `tests/drives` checks array drive letters on real Windows with WSL.

</details>

## Licence
Created by Miccy D with AI assistance. [MIT](LICENSE). See also [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
