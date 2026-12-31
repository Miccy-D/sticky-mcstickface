# Sticky McStickface: Learner's Edition

**This is a fun experiment for learning, not a security product.** It hasn't been independently reviewed. Play with it, break it, and don't rely on it for real secrets. **SECURITY.md** lists what we already know is wrong with it.

Pictures were taken in simulation mode with its banner hidden, so your sticks will have different names.

<!-- github -->
## Contents

Tap a line to jump to it.

- [Start here](#start-here)
  - [First time](#first-time)
- [What it needs](#what-it-needs)
  - [Getting Linux for arrays](#getting-linux-for-arrays)
- [Sticks](#sticks)
  - [What the labels mean](#what-the-labels-mean)
  - [New sticks](#new-sticks)
  - [Switch a stick off without touching it](#switch-a-stick-off-without-touching-it)
  - [Settings](#settings)
- [Vaults](#vaults)
  - [Make a vault](#make-a-vault)
  - [Open a vault](#open-a-vault)
  - [Change what's inside](#change-whats-inside)
  - [Save copies to your PC](#save-copies-to-your-pc)
  - [Look after a vault](#look-after-a-vault)
  - [If a stick goes missing](#if-a-stick-goes-missing)
  - [Keep a record](#keep-a-record)
- [Arrays](#arrays)
  - [Choose how to join them](#choose-how-to-join-them)
  - [Make an array](#make-an-array)
  - [Use it safely](#use-it-safely)
  - [See how much will fit](#see-how-much-will-fit)
  - [The fun bit: pull one out](#the-fun-bit-pull-one-out)
  - [Replace a lost stick](#replace-a-lost-stick)
  - [If the old stick comes back](#if-the-old-stick-comes-back)
  - [If it stops](#if-it-stops)
- [Treasure hunts](#treasure-hunts)
  - [Run a safe hunt](#run-a-safe-hunt)
- [Health checks](#health-checks)
- [Not just for games](#not-just-for-games)
- [Learn with it](#learn-with-it)
- [Using them together](#using-them-together)
- [If something goes wrong](#if-something-goes-wrong)
  - [Report a problem](#report-a-problem)
  - [Activity](#activity)
- [The story behind it](#the-story-behind-it)
- [Privacy](#privacy)
<!-- /github -->

## Start here

Sticky McStickface keeps old Kingston DT5000 sticks useful. When you plug one in, it logs you in with your own password, and it gives you four things to do with a pile of them:

- **Vaults** split your files across several sticks, so no single stick can open them.
- **Arrays** join several sticks into one folder you can use like a drive.
- **Treasure hunts** hide a secret message across sticks, with a clue on each.
- **Health checks** find out which sticks you can trust.

### First time

1. The app asks for a password when it first opens. If your sticks are already in use, type the one they have. If they are brand new, choose one: 6 to 128 characters, with at least three of capitals, lower case, digits and symbols. Click **Save password**.
2. Plug in one stick. If it is brand new, the app offers to set it up for you. See **New sticks** below.
3. Plug in the rest, one at a time. The app logs in to each one by itself.

**You need the password.** The app types your saved password into Kingston's own login window, as you would. It isn't a way around the encryption: it cannot recover, guess or bypass a password, and it cannot remove the stick's encryption or its small CD drive.

**Unofficial.** This app is not made, endorsed or supported by Kingston.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## What it needs

- Windows 10 or 11, 64-bit. No administrator rights are needed.
- Two free drive letters for each stick, and one for each running array.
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

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Sticks

![Each stick has a card showing its state, its space and what is stored on it.](sticks.png)

Click a stick's name to rename it. Naming sticks after where you keep them works well.

### What the labels mean

- **Unlocked**: ready to use.
- **Waiting** or **Unlocking**: sticks unlock one at a time. Leave Kingston's window alone while it works.
- **Needs setup**: a new stick. Click **Set it up**, or finish Kingston's window yourself using your shared password.
- **Setting up**: the app is working through Kingston's setup window. Leave the window and the stick alone.
- **Paused**: the login failed, so the app won't try again by itself. Check the password, then click **Try again**.
- **Check needed**: the stick has a Kingston software version this app doesn't know. Trust it only if you know where the stick came from.

Kingston's programs can stay running after a stick is pulled out, and stop the next stick from opening. The app closes those left-behind programs, but never ones for sticks that are still plugged in.

If Kingston's login window doesn't open, the app restarts the stick's Kingston program once and waits again. This happens before any password is entered, so it can't use up a try.

A DT5000 locks itself after 10 wrong passwords and must then be formatted. The app stops after 5 failed tries of its own to keep you away from that limit.

### New sticks

A brand new DT5000 needs Kingston's setup window finished once. The first time the app sees one, it asks whether to do that for you, now and for every new stick.

![The app asks once before it sets up any stick.](new-stick.png)

If you agree, it accepts Kingston's licence for you, enters your shared password, leaves the contact details blank and sets the password reminder to "Set up with Sticky McStickface". To read the licence first, click **Next** in Kingston's window before you answer.

![A new stick being set up. It takes a minute or so.](setting-up.png)

- **It stops if anything looks unfamiliar.** Kingston's window stays open for you to finish yourself, using your shared password.
- **It never sets up a stick it has unlocked before**, because setting one up again may erase it. A stick you used before version 0.6 counts once 0.6 has unlocked it.
- To turn this on or off, click **Settings** and use **Set up new sticks**. It also needs **Log in to sticks automatically** to be on. If that is off, click **Set it up** on the stick's card.

### Switch a stick off without touching it

Click **Stick switches** at the top of the app. Each stick gets a switch. Turn one off and the app acts as if you'd pulled it out, which is handy on a projector or when the sticks are out of reach.

![Stick switches. One stick is off, and the vault shows a piece missing.](switches.png)

- **Click a stick** to switch it off, and again to switch it on. **Switch all on** brings every stick back.
- **An amber dot** means the stick holds a piece of a vault or array.
- **If a running array is using it, the app asks first**, and tells you whether the array will keep going or stop.
- **It isn't an eject.** The stick is still plugged in and unlocked, and Windows can still open it. Before you really pull it out, close the app or stop its array.
- **Every stick is on again** when you restart the app, or when you unplug a stick and plug it back in.

While any stick is off, the app stops offering to set up or replace sticks.

### Settings

![Settings holds the switches, the shared password and the PC check.](settings.png)

**Replace array sticks without asking** is explained under **Replace a lost stick** in the Arrays section.

**Stay in front** keeps the app above the folders Windows opens for each new stick. It lets go a few seconds after unlocking finishes.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Vaults

A vault encrypts your files, then splits them so that, for example, any 3 of 5 sticks open them. Keep the sticks in different places. Losing one loses nothing, and someone who finds one can't see what's inside.

**Keep another copy of anything that matters.** Vaults are new and have not been independently reviewed. With too few sticks, nobody can recover the files.

### Make a vault

1. Unlock at least two sticks.
2. Click **New vault**, or drop files onto the Vaults page.
3. Give it a name. The name can be read on every stick, so keep secrets out of it.
4. Drop files or folders in the dashed box, or click it to choose files. For a whole folder, click **Choose a folder**.
5. Tick the sticks to use and choose how many are needed to open it. Leave at least one to spare: if every stick is needed, losing one loses the vault.
6. Click **Create vault**, and leave the sticks plugged in until it finishes.

**Which folder should I pick?** Pick the files where they are now, usually on your PC. The app puts encrypted copies on the sticks for you, so you don't need to make a folder on a stick first.

![Making a vault. The green text tells you what your choice means.](new-vault.png)

### Open a vault

![A vault that is ready to open. Each block is one piece.](vaults.png)

Plug in enough of its sticks and click **Open**. You see the files inside and can click one to open it.

![The files inside a vault.](inside.png)

Files opened this way are temporary, read-only copies. They are deleted when too few sticks are left or the app closes. Changes to them are not saved back: save your own copy, then drop it on the vault to replace the old one. Programs and scripts can't be opened from this list.

### Change what's inside

All of the vault's sticks must be plugged in and unlocked. If one is lost, use **Replace missing stick** first.

1. Click **Edit** on the vault, or drop files straight onto it.
2. Drop files in the dashed box, or click it to choose them. Drop them on a folder in the list to put them inside it. The box says where they will go before you let go.
3. Drag a file or folder onto another folder to move it.
4. Click **Remove**, or press Delete, to take something out. You can also change the vault's name at the top.
5. Click **Save changes** and leave the sticks plugged in.

![Editing a vault. Each change is marked, and nothing happens to the vault until you save.](edit-vault.png)

**Undo**, or Ctrl+Z, takes back one change at a time until you save. The app warns you before you lose anything: when a file has the same name as one inside, when saving would remove or replace files for good, and when you close without saving.

**Saving is safe to interrupt.** The app writes a complete new version, checks it, and only then deletes the old one. If you cancel, or a stick is pulled out before that check, the old vault still opens. This needs free space on each stick for both versions, and takes about as long as making the vault again.

- After a power cut you may see the vault twice. Open the newer one, by its date, to check it, then delete the older one.
- Removed files are deleted from the sticks, not wiped. Someone with enough of the sticks and recovery tools might get them back.
- Files you add stay on your PC too.

You can't change which sticks a vault uses, or how many are needed. Make a new vault for that.

### Save copies to your PC

Click **Save copies to this PC** to get everything out. The app shows where the copies will go before it saves anything.

![Choose where the copies go, or use the suggested folder.](save-copies.png)

Saved copies are ordinary files and are **not encrypted**. The vault stays on the sticks.

### Look after a vault

Click **More** on the vault for these:

- **Check and repair** reads every piece and mends any damage it can.
- **Change the key** writes a new version with a new key, so pieces on old or lost sticks no longer count towards it. All of the vault's sticks must be plugged in, with room for both versions.
- **Delete this vault** removes the pieces on the sticks plugged in now.

To replace a lost stick, see **If a stick goes missing** below.

**Delete all** removes every vault from the sticks plugged in. Arrays, treasure hunts and your other files are left alone.

### If a stick goes missing

Every vault card says how things stand, and the app speaks up when you unplug a stick that matters. This is what it means for a vault that needs any 3 of its 4 sticks:

- **4 here:** everything is fine. You can lose one stick.
- **3 here:** it still opens, but if one more goes it won't. If the missing stick is lost for good, replace it now.
- **2 here:** it won't open, **even if you add new sticks**. A new stick has no piece of the vault, and a missing piece can only be rebuilt while 3 others are plugged in.

![What happens to a vault that needs any 3 of its 4 sticks.](vault-pieces.png)

![This vault still opens, but it has no stick to spare.](vault-edge.png)

**Too few sticks isn't the end** if you still have one of the missing ones. Plug it back in and the vault opens again. Click **What to do** to see which ones are missing.

![What to do when too few sticks are here.](vault-help.png)

If fewer than 3 of its original or rebuilt pieces still exist, nobody can open that vault. That is why you should keep another copy of your files.

#### Replace one stick

1. Plug in and unlock enough of the vault's other sticks to open it, plus the stick that will take over. It needs enough free space, and its other files are left alone.
2. Click **Replace missing stick**, check the choices, then click **Replace it**. When you plug in a brand new stick, the app may offer this by itself. It always asks first.
3. Leave every stick plugged in until the app says it has finished.

![Choose what is missing and which stick takes over.](vault-replace.png)

![The app can offer a brand new stick to a vault that needs one.](vault-offer.png)

#### Replace several sticks

**Do one at a time.** To move a 3-of-4 vault onto two new sticks:

1. Take out one original stick. Three are left, so the vault still opens.
2. Plug in the first new stick, click **Replace missing stick**, and wait for it to finish. All 4 pieces are here again.
3. Now take out the second original and do the same with the second new stick.

Taking both out first doesn't work, because only 2 pieces are left to rebuild from.

#### Old sticks still count

Replacing a stick doesn't cancel the piece on the old one. In the example above, someone with both old sticks needs only one more to open the vault. If you still have an old stick, plug it in with the others and click **Remove extra piece**. If it was lost and that worries you, choose **More**, then **Change the key**. Old pieces can't be used with the new version. Someone who already has enough old pieces, or a copy of the files, can still read what they have.

### Keep a record

A record is a list of what happened to a vault: what went in, who handled it, and whether it still matches. It's optional, and it shows if someone changes it later.

1. Choose **More** > **Record**, then **Start a new one**. Pick somewhere private to keep the file.
2. Choose what happened, type your name, and add a note if it helps.
3. Click **Add to the record**, and leave the sticks plugged in until it finishes.

![A record of a vault. All five sticks agree with it.](record.png)

- **Deposit** reads every file and notes its fingerprint. Start with this.
- **Check** reads them again and tells you if anything is different.
- **Handover** and **Release** say who got a stick or the contents, and why.
- **Note** is for anything else, such as a bag number or the date of the next check.

**Entries can't be edited or removed.** Each one locks those before it, so check your typing first. To correct a mistake, add a note.

**Keep the fingerprint somewhere else.** Click **Copy fingerprint** and send it to someone you trust. Later, paste it in and click **Compare** to see whether anything before it has changed. The vault's sticks keep a copy too, and the app warns you in red if they disagree.

**It isn't private or signed.** Anyone who has the file can read the names you typed and the vault's file names. It shows what was typed and when the PC thought it was, not who was really there.

The **Records** button at the top of the page opens a record without its vault, to read it or add a handover, release or note.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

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
4. Click **Create array**. Large arrays take several minutes, because every part is written in full.
5. Click **Open folder** and use it like any other folder.

![Making an array. The green text shows the space you get and what you can afford to lose.](new-array.png)

### Use it safely

![A running array.](arrays.png)

- **Click Stop array before you unplug its sticks.** Wait for the message that says they are safe to unplug.
- An array doesn't start by itself. Next time, plug in its sticks and click **Start**.
- Closing the app stops its arrays first. It shows a message while it does, so leave the sticks in until the window has gone. If a file on an array is still open, it asks what to do.

### See how much will fit

When an array starts, the app asks Windows to give it a drive letter, usually Z. Open **This PC** and look for **Network Drive** to see its size and free space. Windows calls it that because it reaches Linux as if over a network, but the files are on your sticks. The array's card tells you which letter it has.

If Windows won't give it a letter, the array stays a folder and its card shows the space instead. A folder's **Properties** in Windows only adds up the files in it, so an empty array says 0 bytes.

### The fun bit: pull one out

With Shared safety, Mirror or Double safety, you can pull a stick out while the array is running. The files keep working.

![One stick is out and the files still work.](array-short.png)

Plug it back in. Once its card on the **Sticks** page says Unlocked, it rejoins and is rebuilt from the others. You can keep using your files, but don't pull another stick until it finishes.

![The returned stick being rebuilt.](array-rebuild.png)

No hands free? **[Stick switches](#switch-a-stick-off-without-touching-it)** do the same from the screen.

**Check sticks agree** reads the whole array and confirms that every stick matches.

### Replace a lost stick

If a stick is lost or broken, another can take its place. This works for Shared safety, Mirror and Double safety, as long as enough of the other sticks are here.

- **With a brand new stick:** plug it in. Once it is set up, the app offers to use it. Click **Replace it**.
- **With any other stick:** click **Replace missing stick** on the array and choose which to use. It needs enough free space, and its own files are left alone.

![A new stick can take over from a missing one.](replace-offer.png)

The app gets the stick ready, then fills it in from the others. You can keep using your files, but don't pull another stick until it finishes. If the array isn't running, the stick is filled in when you next click **Start**.

![The new stick being filled in.](replace-rebuild.png)

**To skip the question**, click **Settings** and turn on **Replace array sticks without asking**. If a running array is missing a stick, the next brand new one takes its place. Leave this off if you like pulling sticks out for fun.

### If the old stick comes back

What it holds of the array is out of date, so the app doesn't use it. Click **Choose what to do**, or **Returned stick** on the array.

![Choose what happens to a stick that has been replaced.](old-stick.png)

- **Keep as a spare**: leave it plugged in. If another stick is missing for 30 seconds while the array is running, the spare takes over. Click **Stop using spare** to change your mind.
- **Add another copy**: for a Mirror only, once no stick is missing. It joins as one more stick. The array gets safer, not bigger. **Add another copy** on the array does the same with any stick.
- **Delete old piece**: the stick is free for something else.

The app remembers replacements on this PC. If you use the array on another PC, delete the old piece first so the two can't be mixed up.

A spare or an extra stick can't add space to Shared safety or Double safety. Make a new array for that.

### If it stops

Pulling out more sticks than it can spare stops the array. Plug them all back in and click **Start**. If the pieces don't agree, the app offers to recover it using the newest ones. Anything saved around the time it stopped may be lost.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Treasure hunts

Split a secret message across sticks, hide them, and leave a clue on each.

1. Click **Make a hunt** and give it a name.
2. Write the secret message, tick the sticks and type a clue for each.
3. Choose how many sticks players must find, then click **Create hunt**.
4. Hide the sticks. A clue is shown when its stick is unlocked.

![Making a hunt.](new-hunt.png)

![Clues appear as sticks are found.](hunt.png)

Finds are remembered until the app closes, so players need only one USB port. The PC they use needs this app and the sticks' password. When enough have been found, click **Open the treasure**.

### Run a safe hunt

A hunt teaches people to pick up USB sticks and plug them in, which is normally a bad idea. A stick found lying around could have been swapped, or loaded with something harmful. So plan it like this.

**Use a separate PC for the game.** Not yours, and not one from work.

1. Use an old PC with nothing personal on it, and with Windows freshly reset. Don't sign in to email, banking or cloud storage.
2. Install this app, save the hunt's password, then disconnect it from the internet and your home network.
3. In Windows, search for **AutoPlay settings** and turn AutoPlay off.
4. Afterwards, reset that PC before anyone uses it for something else.

**Give the hunt its own password.** Everyone at the game PC can use it, so never use the password from your everyday sticks. Set it with Kingston's own software before you make the hunt.

**Keep hunt sticks for hunts.** Move your own files, vaults and arrays off them first. Anyone who can unlock a stick can read ordinary files on it.

**Make sure you get your own sticks back.**

- Write down each stick's serial number, shown on its card, and put your own mark on it.
- Tell players what your sticks look like. If they find any other USB stick, they should leave it where it is or hand it in, not plug it in.
- At the game PC, check the mark before a stick goes in. If the mark is wrong or the stick has been opened, don't use it. This app can't make an unknown USB device safe: some pretend to be a keyboard and start typing as soon as they are plugged in.

**Protect the sticks.**

- Put each one in a small sealed bag, with a second bag or a tin if it is outdoors. Keep them out of puddles, direct sun and hot cars.
- Make a few more pieces than players need, so one lost or broken stick doesn't end the game.
- Keep your own copy of the secret message, and test the whole hunt before you hide anything.
- Collect every stick at the end and count them.

**Choose hiding places with care.**

- Use your own home or garden, or ask permission first. An unattended package in a public place can cause a real alarm.
- Avoid roads, water, heights, electrics and anywhere a player would have to climb or dig.
- Small sticks and bags are a choking risk, so keep them away from very young children.
- Clues can be read by anyone who can unlock the stick. Don't put addresses, door codes or children's full names in them.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Health checks

![Results stay with each stick.](health.png)

Tick the sticks, then click **Quick check** for 128 MB or **Full check** for all the free space. The app writes test data, reads it back from the stick and deletes it. Your files are left alone.

The list at the bottom of this page shows what the app has been doing, and is where you report a problem. See **If something goes wrong**.

A pass means no fault was found today. It doesn't promise the stick will last. If a stick fails, don't trust it with anything.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Not just for games

A vault means no one person can open a secret alone, and no one lost stick can destroy it. Organisations use the same idea for these, and you can try each one in miniature with made-up secrets:

- **Emergency access.** Put the password for an emergency admin account in a 3-of-5 vault, and give the sticks to five people or safes. Any three can get in. Two can't.
- **Backup and recovery keys.** Keep an offline copy that survives a fire in one building.
- **Handing over.** Leave instructions for a business or family that open only when two trusted people agree.
- **Code escrow.** Supplier, customer and a neutral party each hold one stick of a 2-of-3 vault. Use it as a backup copy, not the main one.
- **Provenance.** Keep a record of what went in and who has held it since.

**Choose the numbers with care.** The number needed is how many people must agree. The number to spare is how many sticks you can lose. Don't need every stick, or one failure locks everyone out.

**Make it a routine.** Keep a record of who holds each stick. Every three months, and when someone leaves, bring them together, run **Check and repair**, and add a **Check** to the record.

**Refresh old sticks.** Flash memory fades when it's left without power, and reading it doesn't renew it. Once a year, use **Change the key**, which writes every piece again. The app doesn't remind you yet, so put the dates in your calendar.

**Keeping and deleting.** If there is a date to keep something until, or a legal hold on it, write that in a **Note**. The app won't stop anyone deleting it. Under a legal hold, ask before you edit, refresh or delete anything.

**When something happens.** After losing a stick, replace it and then use **Change the key**. After using the secret in an emergency, change the secret itself.

**Know the limits.**

- The encryption has not been independently reviewed or certified. Always keep another way in, and don't use this where rules require an approved product.
- Once a vault is open, the whole secret is on that PC. Use a clean one, disconnected from the internet.
- The app checks sticks, not people. Someone who collects enough sticks and knows their password can open it alone. A record shows later changes, but it can't prove who typed it.
- **Arrays don't do this.** They keep files available when a stick fails, but anyone at the PC can read them.

There is a longer guide, with a step-by-step kit, in **SERIOUS-USES.md**. It comes in the zip and is on the app's GitHub page.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Simulation mode

A safe place to test, with nine pretend sticks. Click **Simulation** at the top of the app, or double-click **Try the simulation** in the folder you extracted.

![Simulation mode. The edge glows, and the pretend sticks are in a row at the top.](simulation.png)

- **You can't miss it.** The window has a glowing edge and says **SIMULATION MODE** in big letters.
- **It has no access to your real sticks**, and uses made-up files. It won't open real records or save copies anywhere else.
- **Click a pretend stick to unplug it.** Click again to plug it in. An amber dot means the stick holds a piece of a vault or array.
- **Plug all in** puts every stick back.
- **Leave simulation**, or **Back to the app**, closes it and deletes its temporary files. The normal app is minimised while the simulation is open, and comes back afterwards.
- **The Learn tab** is only in the simulation when you start it by itself. Opened from the app, it isn't needed twice.

Vaults use the real encryption. Arrays are only acted out, and health checks test your PC's own disk, so their speeds mean nothing.

## Learn with it

The **Learn** tab has sixteen short labs on security ideas. You need no sticks, and nothing there can harm your files.

![The Learn tab. Pick any lab, or start with the one at the top.](learn.png)

The coloured label says how you do each lab:

- **Use the app** labs happen in simulation mode, with pretend sticks and a guide.
- **Try it here** labs have a working example on the page.
- **Talk it through** labs are for discussion, so there's nothing to test.

### How a lab works

Each lab has five short steps. Move through them with **Next** and **Back**, or click a step's name.

1. **Guess** before you know. There are no marks, and a wrong guess helps you remember.
2. **Watch** a short animation. Click **Start**, then **Next** and **Previous** to go one part at a time, or **Auto play** to sit back. Each part is read aloud, and the words are in the picture too. **Turn sound off** if you'd rather read. The app remembers that. The bars underneath fill up as you go.
3. **Try it** yourself.
4. **Check** how your guess did, then answer two questions from memory.
5. **Real world** shows how the idea works at full scale, and where this small model stops being true.

![Step 2: watch the idea, one short caption at a time.](learn-watch.png)

### Labs you try on the page

Labs on hashing, encryption, keys, proof, sign-in and ledgers have a working example. They use real cryptography on made-up messages. Nothing you type is saved.

![Step 3: lock a message for Ann, then see who can open it.](learn-try.png)

### Labs with sticks

These happen in **[simulation mode](#simulation-mode)**, so your real sticks aren't involved. Click **Open in simulation mode** and a guide starts. When you finish, you come back to the lab. If you started the simulation by itself, choose the lab there and click **Start, with a guide**.

![The guide stays at the bottom. It ticks off each step when you've done it.](learn-guide.png)

- **Show me where** puts a ring round the button to click.
- **Add sample files** adds some made-up photos.
- When it's time to unplug something, the row of pretend sticks at the top lights up. Click a stick.
- Most steps tick themselves off. Click **Next step** when you've seen what changed.
- **Leave the guide** closes it at any time.

![Step 4: see what happened, then check what you remember.](learn-check.png)

### Quick quizzes

Click **Start a quiz** for five questions from every topic, or pick one topic. You see why each answer is right as soon as you choose. Questions you missed come back first next time.

![Each answer is explained straight away.](learn-quiz.png)

### Your progress

The **Learn** tab shows which labs you've finished and how far you got in the others. **Continue** takes you back to the same step. **Copy progress** makes a list to paste into a message, such as one to a teacher. **Clear progress** forgets it all.

It's kept in one file on your PC, and nothing is sent anywhere.

### Teaching a group

Click **Larger text** when you use a projector. The animations are read aloud, so connect the speakers or turn the sound off. With real sticks, use **[Stick switches](#switch-a-stick-off-without-touching-it)** to take one away without leaving the keyboard. **For teachers** has advice on running a session, and a table linking each idea to its full-size version. **LABS.md**, in the zip and on GitHub, has the same words for printing.

The app remembers which labs you've finished, on this PC only. **Start over** clears that.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Using them together

Vaults, arrays, hunts and your own files can share the same sticks. Each keeps to its own folder: `StickyVault` for vaults and hunts, `StickyArray` for arrays, `StickyRecord` for the fingerprints of records. Don't rename or delete what is inside them yourself.

![Each card shows what a stick holds, and warns you while an array is using it.](sticks-in-use.png)

One big job runs at a time. While you make a vault or run a health check, other buttons wait. Sticks in a running array slow everything else down.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## If something goes wrong

- **The next version's zip won't extract.** Right-click it, choose **Properties**, tick **Unblock**, click **OK**, then extract it. Only do this for a copy from the app's own GitHub page.
- **A vault won't open after you swapped sticks.** New sticks don't hold any of it. Plug an original back in, then see **If a stick goes missing** in the Vaults section.
- **A vault or array is missing.** Check that its sticks say Unlocked, then click **Check sticks again**. It tells you what it found.
- **A stick won't unlock.** Click **Try again**. If that fails, unplug it, wait a few seconds and plug it back in. Close any Kingston windows left open.
- **A stick won't rejoin its array.** It has to unlock first. On the **Sticks** page, click **Try again** if it isn't unlocked. If it is, click **Check sticks again** on the Arrays page. The button turns amber when a stick needs it.
- **A stick has no drive letter.** Windows has run out. Unplug other drives, then plug the stick back in.
- **Linux isn't answering.** Close your Linux windows, then run this in PowerShell. It stops everything running in WSL.

      wsl --shutdown

- **A running array has no drive letter.** Unplug a drive you aren't using to free a letter, then stop the array and start it again. The activity list on the **Health** page says why if Windows refused.
- **An array can't be stopped.** A file or folder on it is still open somewhere. Close it and try again.

### Report a problem

As soon as it happens, open the **Health** page and click **Report a problem**. If a message about a failure is showing, you can click **Report this** beside it instead.

1. Say what you were doing and what went wrong.
2. Read the details underneath. The app takes out the names you chose, serial numbers and file paths. You can change or delete anything else.
3. Click **Continue on GitHub**. Your browser opens with the report filled in. GitHub receives the text when the page opens, but **nothing is posted until you click Create there.** You need a free GitHub account, and anyone can read what you post.

![A report, with everything that would be shared on show.](report.png)

No GitHub account? Click **Copy** and paste it wherever you like.

**Save full report** puts a more detailed file on your Desktop. It includes the names of your sticks and vaults, serial numbers, and top-level file names on the sticks, so send it only to someone you trust.

Neither one includes your password or what's inside a vault.

### Activity

The list on the **Health** page shows what the app has done. A tick means it worked and an exclamation mark means it needs attention. **Problems only** hides the rest. For older entries, click **Open full log**.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## The story behind it

It began with a job lot of 2 GB sticks from an auction, and no easy way to remove their software or join them into something bigger. Windows had its limits, but Linux inside Windows could build RAID volumes from them. Add a quiet Christmas in 2026, and it would have been rude not to.

The name was only a code name. It stuck. The learning part came later, because its author is an educator and could see what a pile of old sticks might teach.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->

## Privacy

The app has no accounts, adverts or tracking, and it sends nothing by itself. It goes online only if you agree to **Add the RAID tool**, when Ubuntu downloads it from its own package store. **Continue on GitHub** opens your browser with a report for you to check and post.

Your shared password is kept in Windows Credential Manager on this PC. That is convenient, but anyone using your unlocked Windows account can open your sticks.

Created by Miccy D with AI assistance. Free and open source under the MIT licence.

<!-- github -->
[Back to contents](#contents)
<!-- /github -->
