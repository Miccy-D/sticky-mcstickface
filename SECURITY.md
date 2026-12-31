# Please try to break it

**Sticky McStickface: Learner's Edition is a fun experiment.** It exists to show how security ideas work, using a handful of old USB sticks. It is not a security product, and nobody should trust it with secrets that matter.

So if you're about to say "you can't use this in an enterprise", you're right, and we agree.

## What it is, and isn't

| It is | It isn't |
| --- | --- |
| A way to see splitting, voting, hashing and rebuilding happen | An approved or certified product |
| Real, standard algorithms, joined up by hobby code | Independently reviewed |
| Something to pull apart and argue about | A replacement for a key vault, HSM, backup or escrow agent |
| Written by one person with a lot of AI help | Backed by a company, a support desk or any promise |

## Weaknesses we already know

You'll find these quickly, so here they are.

**Design**
- The splitting and file format are home-made around AES-256-GCM, Shamir's scheme and Reed-Solomon. Home-made is where mistakes hide.
- When a vault opens, one PC has the key and the files in memory. Malware on that PC wins.
- The app counts sticks, not people. It can't tell who is holding them.
- Every stick shares one password, kept in Windows Credential Manager. Anything running as you can read it.
- A vault's name, size and numbers aren't secret.
- Deleting isn't wiping. Old pieces may be recoverable from flash memory.
- .NET can't guarantee that secrets are cleared from memory.

**Records**
- Entries aren't signed, and the time comes from the PC's clock.
- Someone with every stick and the file can forge a new history. Only a fingerprint kept elsewhere would show it.

**Logging in for you**
- The app types your password into Kingston's own window. It checks that program first, but it trusts Windows and everything else running on it.

**Arrays**
- They have no encryption of their own, and a helper runs as root inside WSL.

**The download**
- It isn't signed, and you have to click past a Windows warning to run it. That's a bad habit to teach, and signing is on [the roadmap](ROADMAP.md).

**The sticks**
- They're discontinued, their firmware can't be updated by this app, and flash fades when it's left without power.

## Found something else?

**Brilliant. That's the point.** Good places to look are `src/Core/Vault.cs`, `src/Core/Sharing.cs`, `src/Core/RecordBook.cs` and the login code in `src/Windows`.

- **It could hurt someone using it now,** such as a way to run code, leak the password or lose files: please don't publish the details straight away. Open an issue saying only "I have a security problem to report" and we'll agree a private way to share it.
- **It's a design weakness or a better idea:** open an ordinary issue. A clear explanation could become [a lab](LABS.md), with your name on it if you'd like.

There's no bounty, only thanks. Please test on your own sticks and PCs.
