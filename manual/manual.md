# Sticky McStickface manual

For version {version}. Pictures show the built-in demo, so your sticks will have different names.

## Start here

Sticky McStickface keeps old Kingston DT5000 sticks useful. It unlocks them for you when you plug them in, and gives you four things to do with a pile of them:

- **Vaults** split your files across several sticks, so no single stick can open them.
- **Arrays** join several sticks into one folder you can use like a drive.
- **Treasure hunts** hide a secret message across sticks, with a clue on each.
- **Health checks** find out which sticks you can trust.

### First time

1. Plug in one stick. If it is brand new, Kingston's setup window opens. Finish it once, using the password you want for all your sticks.
2. Click **Settings**, then **Set password**, and type that same password.
3. Plug in the rest, one at a time. Each unlocks by itself.

**Unofficial.** This app is not made, endorsed or supported by Kingston. It cannot recover or guess a password, and it cannot remove the stick's encryption or its small CD drive.

## What it needs

- Windows 10 or 11, 64-bit. No administrator rights are needed.
- Two free drive letters for each stick.
- For arrays only: Windows Subsystem for Linux (WSL) with a Linux system such as Ubuntu. Everything else works without it.

Click **Settings**, then **Check this PC**. It shows what you have and gives the exact command for anything missing.

![What it needs checks your PC and gives you any command to copy.](needs.png)

### Getting Linux for arrays

1. Open PowerShell as administrator and run the command below. Restart if it asks.
    wsl --install
2. Open Ubuntu once from the Start menu and choose a name and password.
3. Come back to the app and open the **Arrays** page. If the RAID tool is missing, click **Add the RAID tool**. You need to be online, but you don't need your Ubuntu password.

If WSL is already installed but old, run this instead:

    wsl --update

## Sticks

![Each stick has a card showing its state, its space and what is stored on it.](sticks.png)

Click a stick's name to rename it. Naming sticks after where you keep them works well.

### What the labels mean

- **Unlocked**: ready to use.
- **Waiting** or **Unlocking**: sticks unlock one at a time. Leave Kingston's window alone while it works.
- **Needs setup**: a new stick. Finish Kingston's window using your shared password.
- **Paused**: the last try failed, so the app won't try again by itself. Check the password, then click **Try again**.
- **Check needed**: the stick has a Kingston software version this app doesn't know. Trust it only if you know where the stick came from.

A DT5000 locks itself after 10 wrong passwords and must then be formatted. The app stops after 5 failed tries of its own to keep you away from that limit.

### Settings

![Settings holds the switches, the shared password and the PC check.](settings.png)

**Stay in front** keeps the app above the folders Windows opens for each new stick. It lets go a few seconds after unlocking finishes.

## Vaults

A vault encrypts your files, then splits them so that, for example, any 3 of 5 sticks open them. Keep the sticks in different places. Losing one loses nothing, and someone who finds one can't see what's inside.

**Keep another copy of anything that matters.** Vaults are new and have not been independently reviewed. With too few sticks, nobody can recover the files.

### Make a vault

1. Unlock at least two sticks.
2. Click **New vault**, or drop files onto the Vaults page.
3. Give it a name. The name can be read on every stick, so keep secrets out of it.
4. Tick the sticks to use and choose how many are needed to open it.
5. Click **Create**, and leave the sticks plugged in until it finishes.

![Making a vault. The green text tells you what your choice means.](new-vault.png)

### Open a vault

![A vault that is ready to open. Each block is one piece.](vaults.png)

Plug in enough of its sticks and click **Open**. You see the files inside and can click one to open it.

![The files inside a vault.](inside.png)

Files opened this way are temporary, read-only copies. They are deleted when too few sticks are left or the app closes. Changes are not saved back to the vault. Programs and scripts can't be opened from this list.

### Save copies to your PC

Click **Save copies to this PC** to get everything out. The app shows where the copies will go before it saves anything.

![Choose where the copies go, or use the suggested folder.](save-copies.png)

Saved copies are ordinary files and are **not encrypted**. The vault stays on the sticks.

### Look after a vault

Click **More** on the vault for these:

- **Check and repair** reads every piece and mends any damage it can.
- **Replace a lost piece** rebuilds a missing piece on another stick. The lost stick still counts as a piece if someone finds it.
- **Delete this vault** removes the pieces on the sticks plugged in now.

**Delete all** removes every vault from the sticks plugged in. Arrays, treasure hunts and your other files are left alone.

To change what's in a vault, make a new one and delete the old one.

## Arrays

An array joins sticks into one folder that you use like a drive: copy files in, open them, change them. Linux does the work behind the scenes.

**Arrays are an experiment.** Old USB sticks fail, so keep another copy of anything you store. Files in an array are protected only by each stick's own password, so use a vault for secrets.

### Choose how to join them

- **Shared safety (RAID 5)**: 3 or more sticks. Lose any one and carry on. The best all-rounder.
- **Mirror (RAID 1)**: 2 or more sticks. The same files on every stick, so any one of them is enough.
- **Double safety (RAID 6)**: 4 or more sticks. Lose any two and carry on.
- **Stripe (RAID 0)**: 2 or more sticks. All the space, spread for speed. Lose one and everything is gone.
- **Spanned volume (JBOD)**: 2 or more sticks. All the space, joined end to end. Lose one and everything is gone.

### Make an array

1. Open the **Arrays** page and click **New array**.
2. Name it, tick the sticks, then choose how to join them.
3. Choose how much space to use on each stick. The rest stays free for vaults and other files.
4. Click **Create**. Large arrays take several minutes, because every part is written in full.
5. Click **Open folder** and use it like any other folder.

![Making an array. The green text shows the space you get and what you can afford to lose.](new-array.png)

### Use it safely

![A running array.](arrays.png)

- **Click Stop array before you unplug its sticks.** Wait for the message that says they are safe to unplug.
- An array doesn't start by itself. Next time, plug in its sticks and click **Start**.
- Closing the app stops its arrays for you.

### The fun bit: pull one out

With Shared safety, Mirror or Double safety, you can pull a stick out while the array is running. The files keep working.

![One stick is out and the files still work.](array-short.png)

Plug it back in. Once its card on the **Sticks** page says Unlocked, it rejoins and is rebuilt from the others. You can keep using your files, but don't pull another stick until it finishes.

![The returned stick being rebuilt.](array-rebuild.png)

**Check sticks agree** reads the whole array and confirms that every stick matches.

### If it stops

Pulling out more sticks than it can spare stops the array. Plug them all back in and click **Start**. If the pieces don't agree, the app offers to recover it using the newest ones. Anything saved around the time it stopped may be lost.

## Treasure hunts

Split a secret message across sticks, hide them, and leave a clue on each.

1. Click **Make a hunt** and give it a name.
2. Write the secret message, tick the sticks and type a clue for each.
3. Choose how many sticks players must find, then click **Create**.
4. Hide the sticks. A clue is shown when its stick is unlocked.

![Making a hunt.](new-hunt.png)

![Clues appear as sticks are found.](hunt.png)

Finds are remembered until the app closes, so players need only one USB port. The PC they use needs this app and the sticks' password. When enough have been found, click **Open the treasure**.

## Health checks

![Results stay with each stick.](health.png)

Tick the sticks, then click **Quick check** for 128 MB or **Full check** for all the free space. The app writes test data, reads it back from the stick and deletes it. Your files are left alone.

A pass means no fault was found today. It doesn't promise the stick will last. If a stick fails, don't trust it with anything.

## Using them together

Vaults, arrays, hunts and your own files can share the same sticks. Each keeps to its own folder: `StickyVault` for vaults and hunts, `StickyArray` for arrays. Don't rename or delete what is inside them yourself.

![Each card shows what a stick holds, and warns you while an array is using it.](sticks-in-use.png)

One big job runs at a time. While you make a vault or run a health check, other buttons wait. Sticks in a running array slow everything else down.

## If something goes wrong

- **A vault or array is missing.** Check that its sticks say Unlocked, then click **Look again**.
- **A stick won't unlock.** Unplug it, wait a few seconds and plug it back in. Close any Kingston windows left open.
- **A stick won't rejoin its array.** It has to unlock first. On the **Sticks** page, click **Try again** if it isn't unlocked. If it is, click **Look again** on the Arrays page.
- **A stick has no drive letter.** Windows has run out. Unplug other drives, then plug the stick back in.
- **Linux isn't answering.** Close your Linux windows, then run this in PowerShell. It stops everything running in WSL.
    wsl --shutdown
- **An array can't be stopped.** A file or folder on it is still open somewhere. Close it and try again.

### Report a problem

Click **Report a problem** as soon as it happens. It saves a text file on your Desktop with the activity log, the names of your sticks and vaults, serial numbers, and the names of top-level files on the sticks. It never includes your password or what's inside a vault. Nothing is sent anywhere, so read it before you share it.

## Privacy

The app has no accounts, adverts or tracking, and it sends nothing anywhere. The one time it goes online is if you agree to **Add the RAID tool**, when Ubuntu downloads it from its own package store.

Your shared password is kept in Windows Credential Manager on this PC. That is convenient, but anyone using your unlocked Windows account can open your sticks.

Created by Miccy D with AI assistance. Free and open source under the MIT licence.
