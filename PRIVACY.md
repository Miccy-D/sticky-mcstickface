# Privacy

Sticky McStickface has no accounts, analytics or advertising, and it sends nothing by itself. It goes online only if you agree to **Add the RAID tool**, when Ubuntu downloads `mdadm` from its own package store. Links on the **Learn** tab open in your browser, and only when you click them.

It keeps these on your PC:
- Your shared stick password, in Windows Credential Manager (`StickyMcStickface/DT5000`).
- Settings: stick names, USB device IDs (which include serial numbers), failed-try counts, trusted software versions, and which sticks have been used, replaced or kept as spares.
- An activity log.
- Which steps and labs you have done on the **Learn** tab, and whether you got each quiz question right last time. **Clear progress** deletes this. Your guesses and anything you type there are not saved.

Settings and the log are in `%LOCALAPPDATA%\StickyMcStickface`.

## Reporting a problem

**Report a problem** shows you a report before anything leaves the app. It holds your own words, the app and Windows versions, how many sticks, vaults and arrays there are, and recent activity. The app replaces the names you gave things, serial numbers, file paths and email addresses. It can miss things, so read it.
- **Continue on GitHub** opens your browser at GitHub with the report filled in. GitHub receives that text when the page opens, but nothing is posted until you click **Create** there. Posted issues are public.
- **Copy** puts the same text on your clipboard.
- **Save full report** saves a file on your Desktop and sends nothing. It is not cleaned. It includes the activity log, stick, vault and array names, connected USB drives and their serial numbers, the paths of running Kingston programs (which can include your Windows user name), the name of your Linux system, and the names and sizes of files at the top level of your unlocked sticks. Send it only to someone you trust.

None of these include your password, or the names or contents of files inside a vault.

## Setting up new sticks

If you agree, the app fills in Kingston's setup window for you. Your shared password goes only into that window, and the contact details are left blank. The reminder it sets is a fixed line, usually "Set up with Sticky McStickface". Anyone who plugs in the stick can read it, and it gives nothing away about your password.

## Removing everything

Click **Settings** > **Change password** > **Remove**, close the app, then delete that folder.

## What is on your sticks

Vaults and treasure hunts are stored only on the sticks you choose, in a folder called `StickyVault`. The app keeps no copy of their keys. Opening a file from a vault's list makes a temporary copy in the `Opened` folder beside the settings, deleted when the vault is no longer available or the app closes or next starts. Vault names and results appear in the activity log, along with the folder you restored to. The last health-check result for each stick is saved with its settings.

**Records** are files you save where you choose. They are not encrypted. Each holds the names and notes you type, the times, and the vault's name. After a deposit, it also holds the name, size and SHA-256 of every file in the vault. **Save a readable copy** puts the same details in a text file beside it. The sticks taking part keep only entry numbers and hashes, in a folder called `StickyRecord`. Those stay if you delete the vault, so delete that folder yourself if you no longer want it. The names and notes you type don't go in the activity log.

Arrays are stored in a folder called `StickyArray` on each stick. The array's name, type and size are readable by anyone who can open the stick, and its files are not encrypted beyond the stick's own protection. While an array runs, Linux can keep parts of its files in memory.
