# Quick quizzes

**The easiest way to use these is in the app.** Open the **Learn** tab and click **Quick quiz**. It asks five at a time, explains each answer, and brings back the ones you missed. This page has every question, with its answer, so don't read on if you want to be tested.

These go with [the labs](LABS.md). To suggest a better question, change this file: the app reads it when it's built.

## One letter changes everything
<!-- quiz: avalanche -->

**Q1. You hash a report on Monday and again on Friday. The two hashes differ in almost every character. What do you know?**

- [ ] Most of the report was rewritten
- [x] Something changed, but not how much
- [ ] The hash was made with the wrong key

> Even a one-letter change flips about half the bits. A hash tells you **that** something changed, never how much.

**Q2. A website offers a file and its SHA-256 hash on the same page. Someone breaks into the site. Does the hash protect you?**

- [x] No, they can replace both
- [ ] Yes, hashes can't be faked
- [ ] Yes, if the hash is long enough

> The hash is only as trustworthy as the place you got it from. Get it from somewhere else if it matters.

## Two texts, one hash
<!-- quiz: collision -->

**Q1. Why does a hash need far more bits than you'd expect?**

- [ ] Longer hashes are quicker to work out
- [x] Any two files may match, so collisions turn up sooner than you'd think
- [ ] Each bit stores part of the file

> It's the birthday effect. With 16 bits you expect a match after about 300 tries, not 65,536.

**Q2. An old system uses MD5 to show that contracts haven't been swapped. What's the problem?**

- [ ] MD5 can be decrypted
- [ ] MD5 is too slow
- [x] Someone can make two contracts with the same MD5

> MD5 collisions can be made on purpose, so a match no longer shows that it's the same document.

## One key for everyone
<!-- quiz: symmetric -->

**Q1. You change one bit of a locked message and try to open it with the right key. With AES-GCM, what happens?**

- [x] It's refused
- [ ] It opens with one wrong letter
- [ ] It opens normally

> AES-GCM checks that nothing was changed before it gives you anything. You never get a half-right answer.

**Q2. Ten people share one passphrase for a locked file. One of them leaves. What's the safest next step?**

- [ ] Nothing, they can't remember it
- [x] Lock the file again with a new passphrase
- [ ] Ask them to forget it

> With one shared key, everyone who knows it can open the file. The only way to take that back is to change the key, and any copy they kept still opens.

## A key you can shout about
<!-- quiz: pairs -->

**Q1. Ben wants to show that a message really came from him. What does he sign it with?**

- [ ] Your public key
- [ ] His public key
- [x] His private key

> Only Ben has his private key, so only he can sign. Anyone can check it with his public key.

**Q2. Someone posts a public key online and says it's Ann's. What should you check first?**

- [x] That it really belongs to Ann
- [ ] That it's kept secret
- [ ] That it's long enough to read aloud

> Public keys aren't secret. The risk is using the wrong person's. Certificates exist to show whose key is whose.

## Prove it without showing it
<!-- quiz: proof -->

**Q1. After 20 good rounds of a zero-knowledge proof, what have you learned about the secret itself?**

- [ ] About half of it
- [ ] All of it, if you wrote everything down
- [x] Nothing

> You're convinced that they know it, and that's all you've learned.

**Q2. A bluffer has a 1 in 2 chance of passing each round. How likely are they to pass three in a row?**

- [x] 1 in 8
- [ ] 1 in 6
- [ ] 1 in 2

> Halve it each round: 1 in 2, 1 in 4, 1 in 8. A few more rounds and bluffing is hopeless.

## The code on your phone
<!-- quiz: mfa -->

**Q1. Which of these is two different kinds of proof?**

- [ ] A password and a PIN
- [x] A password and a security key
- [ ] A fingerprint and a face scan

> A password is something you know. A security key is something you have. The other pairs are each two of the same kind.

**Q2. A caller says they're from your bank and asks you to read out your six-digit code. What's going on?**

- [ ] They're checking that your phone works
- [ ] The code has already expired, so it's safe
- [x] They may be signing in as you right now

> A code works for anyone who has it, for a short time. Never read one out. A passkey can't be read out at all.

## Rewrite history
<!-- quiz: history -->

**Q1. A record's hashes all check out. What could still be wrong with it?**

- [x] An entry could be untrue
- [ ] An old entry could have been edited
- [ ] Nothing, it's proven

> The hashes show that nothing was changed **afterwards**. They can't tell whether someone wrote the truth.

**Q2. Why keep the latest fingerprint with someone outside the team?**

- [ ] It makes the file smaller
- [x] It can catch a rewrite, even by someone who controls everything else
- [ ] It lets them open the vault

> Someone who controls the PC and all the sticks can rewrite everything, except the copy they can't reach.

## Has it changed?
<!-- quiz: integrity -->

**Q1. A check finds three changed files. Which is the best first question?**

- [x] Were those changes expected?
- [ ] Which virus was it?
- [ ] Who can we blame?

> A check sees changes, not reasons. Compare them with what was approved before you raise the alarm.

**Q2. Where's the worst place to keep the list of good fingerprints?**

- [ ] In a safe
- [ ] With a colleague in another building
- [x] In the same folder as the files, where anyone can edit both

> Anyone who can change the files could change the list to match, and nobody would notice.

## A tiny blockchain
<!-- quiz: ledger -->

**Q1. Someone types the wrong amount into a blockchain and everyone agrees to the block. What does the chain do about it?**

- [ ] Corrects it
- [x] Keeps the mistake safe for ever
- [ ] Refuses the block

> A ledger protects what was written. It has no idea whether it was right.

**Q2. One company holds the only copy of its own blockchain. What's missing?**

- [x] Other people's copies to compare with
- [ ] A bigger puzzle
- [ ] More blocks

> With one copy, the owner can rewrite it and repair every hash. It's the independent copies that catch them.

## Quorum
<!-- quiz: quorum -->

**Q1. A vault needs 3 of 5 sticks. How many can you lose and still open it?**

- [ ] Three
- [ ] One
- [x] Two

> Five take away three is two. Replace a lost stick quickly, before the next one goes.

**Q2. A thief has two sticks from a 3-of-5 vault. How much of the contents can they read?**

- [ ] Two fifths
- [x] None
- [ ] Two thirds

> Pieces don't add up bit by bit. Below the quorum, you can't open anything.

## What a thief gets
<!-- quiz: thief -->

**Q1. Which of these is metadata?**

- [ ] The words inside a letter
- [ ] The key that locks it
- [x] Who the letter is addressed to, and when it was sent

> Metadata is facts **about** the data. It often leaks even when the contents don't.

**Q2. Which is the best name for a vault that holds redundancy plans?**

- [x] Box 14
- [ ] Redundancies Q3
- [ ] Secret HR plans

> Anyone who finds one stick can read the name. Dull is good.

## Someone leaves
<!-- quiz: leaver -->

**Q1. A leaver kept their stick, so you put their piece on a new one. What have you done?**

- [ ] Shut them out
- [x] Got back to full strength, but their old stick still counts
- [ ] Wiped their old stick

> Replacing restores. It doesn't revoke. Change the key as well.

**Q2. You change the key after someone leaves. What can't that fix?**

- [x] Copies they already made
- [ ] Their old stick still counting
- [ ] The missing piece

> An old copy still opens with the old pieces. Change the passwords and secrets that were inside it too.

## Pull a disk
<!-- quiz: raid -->

**Q1. Ransomware encrypts everything on a healthy RAID 5 array. What does the RAID do?**

- [ ] Restores the old files
- [ ] Blocks it
- [x] Faithfully saves the encrypted files on every disk

> RAID copies every change at once, good or bad. You need a backup from before it happened.

**Q2. One disk in a RAID 5 array has failed, and the new one is still rebuilding. What happens if another fails now?**

- [x] Everything on it is lost
- [ ] It carries on more slowly
- [ ] Only the newest files are lost

> RAID 5 survives one failure at a time. Until the rebuild finishes, there's no safety net.

**Q3. A database is split over two servers: customers A to M on one, N to Z on the other. There are no copies. One server fails. What's lost?**

- [ ] Nothing, the other takes over
- [x] Half of the customers
- [ ] Every customer

> Sharding splits data, like a stripe. It adds room and speed, not safety, so real systems also copy each shard.

**Q4. A website uses a CDN. What does it add?**

- [ ] A backup of the website
- [ ] A secret key for each visitor
- [x] Copies closer to visitors, so pages load faster

> A CDN keeps copies near people. They can be slightly out of date, and the original is still needed.

## The 2am call
<!-- quiz: call -->

**Q1. Which of these is the biggest warning sign in an emergency?**

- [ ] Someone reads the rules out loud
- [x] "There's no time for the rules, just give me your stick"
- [ ] The vault needs three people

> Pressure and hurry are how people get talked past good rules. That's why the rules must be short enough to follow at 2am.

**Q2. The emergency password has been used and everything's working again. What must happen to that password?**

- [x] It must be changed
- [ ] It goes back in the vault as it was
- [ ] It's shared, in case it's needed again

> People have now seen it. Change it, lock the new one away, and write down that it was used.

## Choose K and N
<!-- quiz: kn -->

**Q1. You change a vault from 2 of 5 to 4 of 5. What happens?**

- [ ] Harder to steal, and harder to lose
- [ ] Easier to steal, and harder to lose
- [x] Harder to steal, but easier to lose

> A thief now needs four sticks, but losing only two locks you out. Choosing K is always a trade.

**Q2. A 3-of-5 vault has all five sticks in one drawer. What's the real risk?**

- [x] One fire or one thief takes the lot
- [ ] The maths stops working
- [ ] The sticks interfere with each other

> The sums assume that sticks are lost separately. Keep them in different places.

## Mind the gap
<!-- quiz: gap -->

**Q1. A PC has never been online. How could malware still reach it?**

- [ ] It can't
- [x] On something plugged into it
- [ ] Through its clock

> An air gap is only as good as whatever crosses it, and that's often a USB stick.

**Q2. What gets harder when a PC is kept offline?**

- [x] Keeping it up to date
- [ ] Stopping attacks over the network
- [ ] Locking the door

> Every update has to be carried across and checked by hand, so it often doesn't happen.
