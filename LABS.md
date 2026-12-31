# Learner's Edition: security ideas you can hold

Reading that "three of five key holders must be present" is one thing. Pulling out two sticks, then a third, and watching the files disappear is another.

**The easiest way to use these is in the app.** Open the **Learn** tab and pick a lab. Each one takes you through a guess, a short animation, something to try, what happened, and a quick check. This page has the same words, for reading or printing.

**You need:** one Windows PC. No sticks, no Linux and no real secrets. [Download and unblock the zip](README.md#download-and-unblock), extract it, then double-click **Try the simulation**.

![The Learn tab: every lab as a card, grouped by topic.](manual/learn.png)

This is a learning experiment, not a security product.

**Cryptography**

| Lab | Idea | How | Time |
| --- | --- | --- | --- |
| [1. One letter changes everything](#1-one-letter-changes-everything) | Hashing | Try it here | 5 min |
| [2. Two texts, one hash](#2-two-texts-one-hash) | Collisions, and why algorithms retire | Try it here | 10 min |
| [3. One key for everyone](#3-one-key-for-everyone) | Symmetric encryption | Try it here | 5 min |
| [4. A key you can shout about](#4-a-key-you-can-shout-about) | Public and private keys, signatures | Try it here | 10 min |
| [5. Prove it without showing it](#5-prove-it-without-showing-it) | Zero-knowledge proof | Try it here | 10 min |

**Who and what to trust**

| Lab | Idea | How | Time |
| --- | --- | --- | --- |
| [6. The code on your phone](#6-the-code-on-your-phone) | Multi-factor sign-in and phishing | Try it here | 10 min |
| [7. Rewrite history](#7-rewrite-history) | Tamper evidence and witnesses | **Use the app** | 15 min |
| [8. Has it changed?](#8-has-it-changed) | Integrity checks | **Use the app** | 10 min |
| [9. A tiny blockchain](#9-a-tiny-blockchain) | Ledgers and agreement | Try it here | 10 min |

**Sharing and surviving**

| Lab | Idea | How | Time |
| --- | --- | --- | --- |
| [10. Quorum](#10-quorum) | Split knowledge | **Use the app** | 10 min |
| [11. What a thief gets](#11-what-a-thief-gets) | Confidentiality of one lost piece | **Use the app** | 5 min |
| [12. Someone leaves](#12-someone-leaves) | Recovery and revocation | **Use the app** | 15 min |
| [13. Pull a disk](#13-pull-a-disk) | Resilience, and why RAID isn't backup | **Use the app** | 10 min |

**Think it through**

| Lab | Idea | How | Time |
| --- | --- | --- | --- |
| [14. The 2am call](#14-the-2am-call) | Break glass and separation of duties | Talk it through | 30 min |
| [15. Choose K and N](#15-choose-k-and-n) | Architecture trade-offs | Try it here | 20 min |
| [16. Mind the gap](#16-mind-the-gap) | Air gaps, safes and physical security | Talk it through | 15 min |

**Use the app** labs are done with the simulation's sticks, vaults and arrays, with a guide on screen. **Try it here** labs have a working example on the page, but don't use the rest of the app. **Talk it through** labs are for discussion, so there is nothing to test.

**Done a few?** Try a [quick quiz](QUIZ.md): five questions, about two minutes.

**Prefer to listen?** The animations are read aloud in the app, and each one is also a short video here. The voices are computer-generated, in British English.

The times are guesses. [Tell us what they really were](https://github.com/Miccy-D/sticky-mcstickface/issues/4).

Teaching a group? See [For teachers](#for-teachers).

## 1. One letter changes everything
<!-- lesson: Cryptography | avalanche | 5 | Hashing -->

**The idea:** A **hash** turns any text or file into a short, fixed-length fingerprint. The same input always gives the same fingerprint.

**Guess first:** Change one digit of "Pay Ann £100". How much of the fingerprint changes?
- Only the part near that digit
- About half of it
- All of it
<!-- answer: 2 -->

**Watch**
1. A hash turns a whole document into a short fingerprint.
2. Change one small thing in the document.
3. About half of the fingerprint changes.
4. Same input, same fingerprint. Any change, a very different one.

![A long text and a short text each go into a hash and come out the same length.](manual/lab-avalanche.png)

[Watch it as a short narrated video](docs/video/avalanche.mp4), or press **Play** in the app.

**Try it**
1. Change a single digit in the second text. Compare the two patterns: amber squares are the bits that changed.
2. Add a space, or change a capital letter. Is a smaller change safer?
3. Make both texts exactly the same.

**What happened:** About half of the 256 bits flip, however small the change. This is the **avalanche effect**. It means you can't tell a small change from a big one by looking at the hash.

**Check yourself**
- Two files have the same SHA-256 hash. What have you shown? **Answer:** That their contents match. Not who made them, or when.
- Is hashing the same as encryption? **Answer:** No. Encryption can be undone with a key. A hash has no key and isn't meant to be undone.

**Discuss**
- If a small change moved only a few bits, what could an attacker learn?
- You know a hash is of a payment under £1,000. Can you work out the amount?

**In this app:** **Records** use SHA-256, the same hash as here. One changed letter in a record shows up at once. <!-- lab: history -->

**At full scale:** Banks, software shops and courts use hashes to notice one changed byte in a huge file. Guessable things, such as passwords, need slow, salted hashing instead.

**Where the model breaks:** A hash only helps if you can trust where you got it. If someone can swap the file and the hash together, both look fine.

## 2. Two texts, one hash
<!-- lesson: Cryptography | collision | 10 | Collisions, and why algorithms retire -->

**The idea:** There are more possible files than fingerprints, so two files can share one. That's a **collision**. A good hash makes finding one hopeless.

**Guess first:** Compare only the first 16 bits: 65,536 possible values. How many tries before two texts match?
- About 300
- About 32,000
- About 65,000
<!-- answer: 1 -->

**Watch**
1. Two different files normally get two different fingerprints.
2. Files are endless, but fingerprints aren't. Somewhere, two must match.
3. A good hash makes finding a match hopeless.
4. A broken one lets a forger swap a file, and the fingerprint still fits.

![Two different files both lead to the same fingerprint.](manual/lab-collision.png)

[Watch it as a short narrated video](docs/video/collision.mp4), or press **Play** in the app.

**Try it**
1. Click **Find a collision** with 16 bits.
2. Try 24, then 32 bits. Before each one, guess how much longer it takes.
3. Look at the two blocks at the bottom. They differ, but share one MD5 hash.

**What happened:** About 300 tries, not 65,536, because **any** two may match. It's like birthdays: 23 people in a room are enough for a likely match. Every 8 more bits takes about 16 times as many tries.

**Check yourself**
- Someone checks only the first eight characters of a fingerprint. Why is that risky? **Answer:** Eight characters is 32 bits. You just saw how quickly this PC finds a match.
- Why can't MD5 spot tampering any more? **Answer:** People can make two different files with the same MD5 on purpose.

**Discuss**
- Collisions must exist. So what does "secure" mean?
- Your organisation still uses an old algorithm in one forgotten place. How would you find it, and who owns the change?

**In this app:** **Records** keep whole SHA-256 fingerprints, never shortened ones. If you compare one by eye, compare all of it. <!-- lab: history -->

**At full scale:** Finding a collision takes about [half the hash's length in bits](https://csrc.nist.gov/projects/hash-functions), so 128 bits of work for SHA-256. MD5 is [no longer acceptable for signatures](https://www.rfc-editor.org/info/rfc6151/), and NIST wants SHA-1 [gone by the end of 2030](https://www.nist.gov/news-events/news/2022/12/nist-retires-sha-1-cryptographic-algorithm).

**Where the model breaks:** Cutting SHA-256 short makes it weak in a predictable way. MD5 and SHA-1 fell to flaws in their design, which are much harder to see coming.

## 3. One key for everyone
<!-- lesson: Cryptography | symmetric | 5 | Symmetric encryption -->

**The idea:** **Symmetric encryption** uses the same key to lock and to unlock. It's fast, and it does most of the world's encrypting.

**Guess first:** Lock the same message twice with the same passphrase. What do you get?
- The same result both times
- Two results that look alike
- Two completely different results
<!-- answer: 3 -->

**Watch**
1. Ann locks a message with a key.
2. On the way, it's nonsense to anyone else.
3. Ben opens it with the same key.
4. The hard part: how did Ben get that key?

![One key locks a message, and the same key opens it.](manual/lab-symmetric.png)

[Watch it as a short narrated video](docs/video/symmetric.mp4), or press **Play** in the app.

**Try it**
1. Click **Lock it**, then **Lock it** again. Compare the results.
2. Change one letter of the passphrase and click **Open it**.
3. Put the passphrase back. Click **Flip one bit**, then **Open it**.

**What happened:** Each result is different, because something random is mixed in every time. A wrong key and a changed message are both refused. You never get a half-right answer.

**Check yourself**
- Why should the same message look different each time? **Answer:** Otherwise anyone watching could tell when you repeat yourself.
- What's the hardest part of sharing a locked message with a friend? **Answer:** Getting the passphrase to them safely. The next lab is about that.

**Discuss**
- You can't meet your friend. How do you get the passphrase to them?
- Ten people want to talk privately in pairs. How many keys is that?

**In this app:** Every **vault** is locked with AES-256-GCM, using a random key that is then split between your sticks. <!-- lab: quorum -->

**At full scale:** AES protects disks, phones, web traffic and backups. This app's vaults use the same kind, AES-256-GCM, which also spots changes.

**Where the model breaks:** A passphrase someone can guess is the weak point, however strong the lock. Real systems usually use random keys and keep them in special hardware.

## 4. A key you can shout about
<!-- lesson: Cryptography | pairs | 10 | Public and private keys, signatures -->

**The idea:** A **key pair** has two halves. Give your **public key** to anyone. Never show anyone your **private key**.

**Guess first:** You lock a message with Ann's public key. Who can open it?
- Anyone with Ann's public key
- Only Ann, with her private key
- You and Ann
<!-- answer: 2 -->

**Watch**
1. Ann keeps a private key, and gives her public key to everyone.
2. Ben locks a message with Ann's public key.
3. Nobody on the way can open it. Not even Ben.
4. Only Ann's private key opens it.

![Anyone can lock a message with Ann's public key. Only her private key opens it.](manual/lab-pairs.png)

[Watch it as a short narrated video](docs/video/pairs.mp4), or press **Play** in the app.

**Try it**
1. Click **Lock for Ann**. Then try to open it as Ben, and as Ann.
2. Click **Sign as Ann**, then **Check it**.
3. Change one letter of the message and check again.
4. Move the slider to see how many keys a group needs.

**What happened:** Locking uses the **receiver's public key**, so only the receiver can open it. Signing goes the other way: only Ann can sign, and anyone can check.

**Check yourself**
- You want to send Ben a secret. Whose key do you lock it with? **Answer:** Ben's public key. He opens it with his private key.
- A signature checks out. What does that prove? **Answer:** That Ann's private key was used on exactly this message. Not that Ann was the one using it.

**Discuss**
- How do you know that public key is really Ann's?
- What should happen if Ann's laptop is stolen?
- How would you find every key pair in your organisation?

**In this app:** Nothing in the app uses key pairs yet. Signing each entry in a record is [on the wish list](https://github.com/Miccy-D/sticky-mcstickface/issues/20).

**At full scale:** This is behind the padlock in your browser, signed software and smart cards. It's also changing: a big enough quantum computer could break today's key pairs. In December 2026, NIST [brought forward its dates for retiring them](https://www.nist.gov/news-events/news/2026/12/accelerating-cryptographic-algorithm-transition-timelines), in favour of [newer standards](https://www.nist.gov/news-events/news/2024/08/nist-releases-first-3-finalized-post-quantum-encryption-standards).

**Where the model breaks:** Here the app holds everyone's private keys, so it can play every part. In real life nobody should. Real systems also use certificates to show whose key is whose.

## 5. Prove it without showing it
<!-- lesson: Cryptography | proof | 10 | Zero-knowledge proof -->

**The idea:** A **zero-knowledge proof** convinces you that someone knows a secret, [without telling you anything else](https://csrc.nist.gov/glossary/term/zero_knowledge_proof). Picture a cave where two paths meet at a locked door. Ann walks in by either one, then you shout which path she must come back by. If she can open the door, she always can.

**Guess first:** A bluffer can't open the door. How often do they still pass one round?
- Never
- About half the time
- Nearly always
<!-- answer: 2 -->

**Watch**
1. Ann says she can open the door deep in this cave.
2. She goes in by either path while you look away.
3. You shout which path she must come out of.
4. She can always do it, by using the door. A bluffer is right only half the time.
5. Repeat it 20 times, and you're convinced. You still don't know how the door opens.

![A cave with two paths that meet at a locked door.](manual/lab-proof.png)

[Watch it as a short narrated video](docs/video/proof.mp4), or press **Play** in the app.

**Try it**
1. Click **One round** as Ann, who knows the secret.
2. Switch to the bluffer and try a few rounds.
3. Click **20 rounds** as each of them.

**What happened:** Ann never fails. A bluffer passes about half the time, by guessing which question is coming. Twenty in a row is about **one chance in a million**.

**Check yourself**
- Why must the question be random? **Answer:** If a bluffer knew what was coming, they could prepare for just that one.
- You filmed all 20 rounds. Would the film convince someone else? **Answer:** No. You and Ann could have agreed the questions beforehand.

**Discuss**
- What would you like to prove without showing? That you're over 18? That you can afford the rent?

**In this app:** Nothing in the app uses this. It's here because it's a lovely idea.

**At full scale:** One use being worked on is [proving your age without giving your date of birth](https://www.edps.europa.eu/system/files/2025-12/25-12-16_techdispatch-digital-identity-wallet_en.pdf).

**Where the model breaks:** The numbers here are tiny, so a computer could find the secret at once. Real ones have hundreds of digits. And it proves someone knows the secret, not who they are.

## 6. The code on your phone
<!-- lesson: Who and what to trust | mfa | 10 | Multi-factor sign-in and phishing -->

**The idea:** **Multi-factor sign-in** asks for different kinds of proof: something you **know**, something you **have**, something you **are**. Two passwords are still only one kind.

**Guess first:** A fake bank site asks for your password and your six-digit code. You type both. What happens?
- The code is useless to the thief
- The thief can use it if they are quick
- The real bank notices the fake site
<!-- answer: 2 -->

**Watch**
1. The bank and your phone share a secret and a clock, so they show the same code.
2. A lookalike site asks you for the code.
3. It passes the code straight to the real bank, and gets in.
4. A passkey answers only the real site. The lookalike gets nothing.

![Something you know, something you have, and something you are.](manual/lab-mfa.png)

[Watch it as a short narrated video](docs/video/mfa.mp4), or press **Play** in the app.

**Try it**
1. Watch the code change. An authenticator app on your phone can show the same one, if you add the practice key by hand.
2. Type the code and click **Check it**.
3. Sign in to the **real bank** and the **lookalike** with a code.
4. Now do both with a **passkey**.

**What happened:** The phone and the bank share a secret and a clock, so they agree without talking. But a lookalike can pass your code straight on. A **passkey** refuses, because it answers only for the site it was made for.

**Check yourself**
- Is a password plus a memorable word multi-factor? **Answer:** No. Both are things you know.
- Why does a passkey resist a lookalike site? **Answer:** It is tied to the real site's name, so there's nothing useful to pass on.

**Discuss**
- You get the ninth sign-in request tonight, and you didn't start any of them. What do you do?
- The strongest sign-in has a "lost my phone" link. Who answers it?

**In this app:** Nothing in the app uses codes or passkeys. A stick is something you **have**, and its password is something you **know**.

**At full scale:** Codes like these follow [an open standard](https://www.rfc-editor.org/info/rfc6238/). NIST says codes you type in are [not phishing-resistant](https://pages.nist.gov/800-63-4/sp800-63b.html), and that passkeys can be. Any second factor is still far better than none.

**Where the model breaks:** The bank is pretend, and this shows only the main idea of a passkey. A real one keeps its private key inside your phone or security key.

## 7. Rewrite history
<!-- lesson: Who and what to trust | history | 15 | Tamper evidence and witnesses -->

**The idea:** Each entry in this app's **records** carries a hash of the one before. Change an old entry, and every later link breaks. The sticks remember the hashes too, so they act as **witnesses**.

**Guess first:** You neatly cut the last entry off a record file. What gives you away?
- Nothing: the file looks perfect
- The file is damaged
- The sticks remember a later entry
<!-- answer: 3 -->

**Watch**
1. Each entry carries the fingerprint of the one before.
2. Change an old entry, and its fingerprint changes.
3. Now every link after it is broken.
4. Cut the last entry off, and the file looks fine. The sticks remember it.

![Entries in a chain. Changing one breaks every link after it.](manual/lab-history.png)

[Watch it as a short narrated video](docs/video/history.mp4), or press **Play** in the app.

**Try it**
1. Make a vault. Click **New vault**, name it, add the sample files, then **Create vault**. <!-- show: vaults/New vault | do: sample | when: vault -->
2. On the vault, click **More**, then **Record**. Click **Start a new one**. <!-- show: vaults/More -->
3. Add a **Deposit**, then a **Handover** and a **Note**. Use made-up names. <!-- when: entries3 -->
4. Click **Show in folder**, then close the record. Open the file in Notepad, change one letter of a name, and save. Then open **Record** again. <!-- when: recordbad -->
5. Undo that change. Now delete the whole last entry, which is one long line, and save. Open **Record** once more. <!-- app -->

**What happened:** The changed letter breaks that entry and everything after it. The shortened file looks perfect by itself, but **the sticks remember more than the file does**.

**Check yourself**
- Why does changing entry 1 also break entry 2? **Answer:** Entry 2 contains entry 1's hash, which no longer matches.
- Someone controls the PC and every stick. How could you still catch them? **Answer:** Keep the latest fingerprint somewhere they can't reach.

**Discuss**
- The record says Ann handed it over. What proves it was Ann?
- [Would a blockchain help?](SERIOUS-USES.md#would-a-blockchain-be-better) Argue both sides.

**In this app:** This lab uses the app's real **Records**, on a vault's **More** menu.

**At full scale:** Public certificate logs use [append-only, hash-linked records](https://www.rfc-editor.org/info/rfc9162/) that outsiders can check. Security logs are sent to a separate system for the same reason.

**Where the model breaks:** Entries aren't signed, and the PC's clock is trusted.

## 8. Has it changed?
<!-- lesson: Who and what to trust | integrity | 10 | Integrity checks -->

**The idea:** To notice a change, you need a trusted note of how things were. A **Deposit** saves a fingerprint of every file. A **Check** compares the vault with it.

**Guess first:** You add files to a vault on purpose. What will the next Check say?
- That it matches, because you're allowed
- That it changed
- Nothing, until you add a new Deposit
<!-- answer: 2 -->

**Watch**
1. Take a fingerprint of each file while you trust it.
2. Time passes. One file is changed.
3. Compare the fingerprints again.
4. The odd one out is the file that changed. Whether that was allowed is another question.

![A list of fingerprints from before is compared with the files now.](manual/lab-integrity.png)

[Watch it as a short narrated video](docs/video/integrity.mp4), or press **Play** in the app.

**Try it**
1. Make a vault, if you have none. Click **New vault**, name it, add the sample files, then **Create vault**. <!-- show: vaults/New vault | do: sample | when: vault -->
2. Open **More**, then **Record**. Start one, add a **Deposit**, then a **Check**. It should match. <!-- show: vaults/More | when: entries2 -->
3. Close the record. Click **Edit** on the vault, remove a file, and save. <!-- show: vaults/Edit -->
4. Open **Record** and add another **Check**. <!-- show: vaults/More | when: entries3 -->

**What happened:** The record names what went missing, even though **you** did it. It can tell you that something changed. It can't tell you whether that was allowed.

**Check yourself**
- A check says files changed. What do you do first? **Answer:** Find out whether the change was expected. That needs a separate note of what was approved.
- Why must the earlier fingerprints be kept safe? **Answer:** Someone who can change both the files and the fingerprints leaves no trace.

**Discuss**
- How often should you check, and who reads the result?

**In this app:** This lab uses the app's real **Deposit** and **Check** entries.

**At full scale:** File monitoring, software supply chain checks and evidence handling all start with a trusted earlier fingerprint.

**Where the model breaks:** The app compares only when you ask. Real monitoring runs by itself and raises an alarm.

## 9. A tiny blockchain
<!-- lesson: Who and what to trust | ledger | 10 | Ledgers and agreement -->

**The idea:** A **ledger** is a list where each block carries the hash of the one before. On a **blockchain**, many people hold copies and have to agree.

**Guess first:** You change an old payment, then repair every hash after it. Who can tell?
- Nobody
- Anyone who looks at your copy
- Anyone who holds another copy
<!-- answer: 3 -->

**Watch**
1. Ann, Ben and Cara each hold a copy of the same list.
2. Ann changes a payment, then repairs her copy so it looks right.
3. The others compare. Hers doesn't match.
4. If she wins Ben over, two copies out of three now tell the false story.

![Three people hold copies of the same chain of blocks.](manual/lab-ledger.png)

[Watch it as a short narrated video](docs/video/ledger.mp4), or press **Play** in the app.

**Try it**
1. Change the amount in block 2. See what turns red.
2. Click **Repair my copy**. Does it look honest now?
3. Click **Ask the others**.
4. Click **Win Ben over**, then ask again.
5. Turn on the puzzle, change something, and repair it. Watch the number of tries.

**What happened:** Linked hashes make a change obvious. Repairing them hides it from anyone who sees only your copy. **The other copies** catch you, until you win over enough of them.

**Check yourself**
- What does the puzzle add? **Answer:** It makes rewriting history slow and costly. It doesn't make the entries true.
- Everyone agrees the ledger says Ann paid Ben. Did she? **Answer:** Not necessarily. A ledger protects what was written, not whether it was true.

**Discuss**
- Three friends or ten thousand strangers: when is the puzzle worth its electricity?
- One company runs every copy. What does a blockchain add to a signed log?

**In this app:** **Records** link their entries in the same way, and your sticks hold the other copies. <!-- lab: history -->

**At full scale:** NIST's guide says a blockchain is [no silver bullet](https://nvlpubs.nist.gov/nistpubs/IR/2018/NIST.IR.8202.pdf). This app's own records use the same linking, with the sticks holding the other copies.

**Where the model breaks:** There's no network, no signatures and no money here. Real puzzles are enormously harder.

## 10. Quorum
<!-- lesson: Sharing and surviving | quorum | 10 | Split knowledge -->

**The idea:** A **quorum** is the smallest number who must be present. This vault is spread over five sticks, and any **three** open it. Two can fail, and two aren't enough to steal it.

**Guess first:** Two of the five sticks are lost. What can you do?
- Nothing: the files are gone
- Open it as normal
- Open it only with the first three
<!-- answer: 2 -->

**Watch**
1. One vault is split across five sticks.
2. Lose two, and three are left.
3. Any three are enough to open it.
4. A thief with two gets nothing.

![Five sticks. Any three open the vault.](manual/lab-quorum.png)

[Watch it as a short narrated video](docs/video/quorum.mp4), or press **Play** in the app.

**Try it**
1. Click **New vault**, name it and add the sample files. Choose five sticks and set **3** to open it. Click **Create vault**. <!-- show: vaults/New vault | do: sample | when: vault -->
2. Click **Open** and look inside. Then close it. <!-- show: vaults/Open | when: opened -->
3. Unplug one of its sticks, then another. Does it still open? <!-- do: unplug | when: short2 -->
4. Unplug a third. <!-- do: unplug | when: stuck -->
5. Plug any one of them back in. <!-- do: unplug | when: unstuck -->

**What happened:** It opens with five, four or three. With two it doesn't, and **any** third stick will do. No single stick matters, and no single stick is enough.

**Check yourself**
- Two sticks are lost and nobody noticed. Why is that dangerous? **Answer:** The next loss is the last. Someone has to check regularly.
- Why not need all five? **Answer:** Then losing any one stick would lock everyone out.

**Discuss**
- Who should hold the sticks? What if three of them share an office, or a manager?

**In this app:** This is how every **vault** works. You choose how many sticks open it.

**At full scale:** HashiCorp Vault splits its key the same way, with [five shares and a threshold of three](https://developer.hashicorp.com/validated-designs/vault/installation-guide/vms/detailed-design) by default. The backup key for the internet's address book is [split five of seven](https://www.iana.org/dnssec/procedures/ksk-operator/20260921/KSK_Key_Management_Policy_v3.9.pdf).

**Where the model breaks:** Those systems use special hardware and check who people are. This app only sees sticks.

## 11. What a thief gets
<!-- lesson: Sharing and surviving | thief | 5 | Confidentiality of one lost piece -->

**The idea:** One stick holds one **piece** of a vault. By itself it can't open anything. But is it silent?

**Guess first:** A thief opens the piece in Notepad. What can they read?
- Nothing at all
- The name of the vault
- The names of the files
<!-- answer: 2 -->

**Watch**
1. A thief finds one stick.
2. The files inside stay hidden.
3. But the name on the vault can be read.
4. Facts about a secret can leak, even when the secret doesn't.

![A stolen stick shows the vault's name, but not its files.](manual/lab-thief.png)

[Watch it as a short narrated video](docs/video/thief.mp4), or press **Play** in the app.

**Try it**
1. You need a vault. If you have none, click **New vault**, name it and add the sample files. <!-- show: vaults/New vault | do: sample | when: vault -->
2. On **Sticks**, find one that holds a piece and click **Open**. <!-- show: sticks/Open -->
3. Open the `StickyVault` folder, then open the piece in Notepad. Look for words you know. Close it without saving. <!-- app -->

**What happened:** The vault's **name** is there among the nonsense. File names and contents aren't. Facts **about** secret data are called **metadata**, and they often leak.

**Check yourself**
- A vault is called "Q3 redundancies". What has the thief learned? **Answer:** Quite a lot, without opening anything. Choose dull names.
- What else do they learn from finding it? **Answer:** That the vault exists, roughly how big it is, and that there are more sticks to look for.

**Discuss**
- What does the size of an encrypted message, or the time it was sent, give away?

**In this app:** Pick dull names for your own vaults. The name can be read on every stick.

**At full scale:** Email subjects, file sizes and access times can leak from well-encrypted systems too.

**Where the model breaks:** A real DT5000 has its own password in front of this. The simulation doesn't.

## 12. Someone leaves
<!-- lesson: Sharing and surviving | leaver | 15 | Recovery and revocation -->

**The idea:** When someone leaves with a key, there are **two** jobs: get everything working again, and make their key useless. It's easy to do the first and forget the second.

**Guess first:** You rebuild a leaver's piece on a new stick. Is their old stick useless now?
- Yes, it has been replaced
- No, it still counts
- Only if they plug it in
<!-- answer: 2 -->

**Watch**
1. Any three of these four sticks open the vault. One person leaves with theirs.
2. Rebuild their piece on a new stick. The vault is whole again.
3. But their old stick still counts.
4. Change the key, and the old stick is useless.

![A leaver keeps their stick. Changing the key makes it useless.](manual/lab-leaver.png)

[Watch it as a short narrated video](docs/video/leaver.mp4), or press **Play** in the app.

**Try it**
1. Click **New vault**, name it and add the sample files. Choose **four** sticks and set **3** to open it. Leave at least one stick spare. <!-- show: vaults/New vault | do: sample | when: four -->
2. Unplug one of the four. That person has left, and kept their stick. <!-- do: unplug | when: short1 -->
3. Click **Replace missing stick** and choose the spare. <!-- show: vaults/Replace missing stick | when: whole -->
4. Plug the old stick back in. Read what the app says about it. <!-- do: unplug | when: twice -->
5. Unplug it again. Click **More**, then **Change the key**. <!-- show: vaults/More -->
6. Plug the old stick in once more. What does the app say now? <!-- do: unplug -->

**What happened:** After you replaced the stick, the old one **still counted**. Only **Change the key** made it useless.

**Check yourself**
- Which job gets the service running, and which removes access? **Answer:** Replacing the stick restores. Changing the key revokes.
- The leaver copied three pieces last month. Does changing the key fix that? **Answer:** No. They can still open that old copy. Anything secret inside it needs changing too.

**Discuss**
- Where does your organisation do the first job and forget the second?

**In this app:** **Replace missing stick** and **Change the key** are on every vault.

**At full scale:** This is part of managing joiners, movers and leavers. Shared secrets need replacing when someone goes, as well as their account being closed.

**Where the model breaks:** The app can't reach out and wipe an old stick. Neither can most real systems.

## 13. Pull a disk
<!-- lesson: Sharing and surviving | raid | 10 | Resilience, and why RAID isn't backup -->

**The idea:** An **array** joins several sticks into one drive. **RAID 5** can lose any one of them and carry on. It keeps files available. It doesn't keep them secret.

**Guess first:** You delete the wrong folder on a healthy RAID 5 array. How many copies are left?
- None
- One
- Three
<!-- answer: 1 -->

**Watch**
1. An array spreads each file over four sticks, with some spare information.
2. One stick fails. The files are still there.
3. A new stick is filled from the other three.
4. Lose two at once, and everything is gone. Keep a backup too.

![Four sticks act as one drive. One fails and is rebuilt.](manual/lab-raid.png)

[Watch it as a short narrated video](docs/video/raid.mp4), or press **Play** in the app.

**Try it**
1. Click **New array** and name it. Choose four sticks and **RAID 5**, then **Create array**. <!-- show: arrays/New array | when: array -->
2. Unplug one of its sticks. Read the warning. <!-- do: unplug | when: arrayshort -->
3. Plug it back in and watch it rebuild. <!-- do: unplug | when: arraywhole -->
4. Unplug one, then another. <!-- do: unplug | when: arraydead -->

**What happened:** One failure is survived. Two aren't. While it rebuilds, there's **no safety net**. And because every change happens on all the sticks at once, deleting a file deletes it everywhere.

**Check yourself**
- Why isn't RAID a backup? **Answer:** It copies your mistakes, and ransomware, instantly. A backup keeps an earlier version somewhere else.
- What's risky about a long rebuild? **Answer:** A second failure during it loses everything on RAID 5.

**Discuss**
- Which matters more for your system: how much data you can lose, or how long you can be down?

**In this app:** This lab uses the **Arrays** page. With real sticks you also need Linux in Windows, which the app helps you set up.

**At full scale:** Big systems use the same three moves across many machines. They **split** data (sharding), **copy** it (replicas, and the CDNs that bring websites closer to you), or **add spare pieces** (erasure coding). [See how RAID grows into all three](SERIOUS-USES.md#from-raid-to-the-cloud).

**Where the model breaks:** The simulation only acts arrays out. With real sticks and WSL, they are real Linux arrays.

## 14. The 2am call
<!-- lesson: Think it through | call | 30 | Break glass and separation of duties -->

**The idea:** **Break glass** means emergency access: rarely used, hard to misuse, and always noticed. Play it as a table-top exercise. The sign-in system is down, nobody can log in, and a 3-of-5 vault holds the emergency password.

**Guess first:** What goes wrong most easily in a real emergency?
- The encryption is broken
- People skip the rules to help
- The sticks are too slow
<!-- answer: 2 -->

**Watch**
1. It's 2am, and nobody can log in.
2. The emergency password is in a vault. Three of five people must agree.
3. One is on a plane. One says: just take my stick.
4. Good rules are easy to follow when everyone is tired.

![A phone rings at 2am. Five people each hold a stick.](manual/lab-call.png)

[Watch it as a short narrated video](docs/video/call.mp4), or press **Play** in the app.

**Try it**
1. Share out the roles: five stick holders, an approver, a record keeper and an attacker. With fewer people, double up.
2. Act it out. Someone needs the emergency account now.
3. Every few minutes, click **Next surprise**.
4. Afterwards, read the record aloud. Could someone who wasn't there follow it?

**Cards**
- One holder is on a plane.
- A holder says, "Just take my stick, I'm busy."
- A stick doesn't work.
- The caller sounds right, but won't confirm who they are.
- The approver is the person asking.
- A solicitor's letter arrives: [preserve everything](SERIOUS-USES.md#retention-and-legal-holds).
- It's fixed. What has to happen before everyone goes to bed?

**What happened:** The maths rarely fails. **People being helpful** is the usual gap: "just take my stick", "I know her voice". Good rules are short enough to follow at 2am.

**Check yourself**
- Why shouldn't the person asking also approve it? **Answer:** Nobody would be checking them. Splitting jobs like this is called separation of duties.
- It's fixed. What's left to do before bed? **Answer:** Change the password, put the sticks back, write up the record, and tell people it was used.

**Discuss**
- Which roles should one person never hold together?
- What did people agree to that nobody wrote down?

**In this app:** A 3-of-5 **vault** can hold the emergency password, and a **record** can show who opened it. <!-- lab: quorum -->

**At full scale:** Many organisations keep a sealed emergency account like this, and raise an alarm whenever it's used.

**Where the model breaks:** Nobody here is really tired, frightened or being shouted at.

## 15. Choose K and N
<!-- lesson: Think it through | kn | 20 | Architecture trade-offs -->

**The idea:** **K of N** means any K sticks out of N open the vault. A higher K is harder to steal. A lower K is harder to lose. Your job is to choose.

**Guess first:** Which design is best for a small company's recovery key?
- 1 stick, in a very good safe
- 3 of 5, kept apart
- 5 of 5, for the most security
<!-- answer: 2 -->

**Watch**
1. Need too few sticks, and they're easy to steal.
2. Need too many, and you're easily locked out.
3. Three of five is a balance: two can be lost, and two can be stolen.
4. But keep them in one place, and one fire takes them all.

![A balance between being locked out and being robbed.](manual/lab-kn.png)

[Watch it as a short narrated video](docs/video/kn.mp4), or press **Play** in the app.

**Try it**
1. Set **3 of 5**. Click sticks to lose them, or have them stolen. What does it take to be locked out? To be robbed?
2. Try **5 of 5**, then **1 of 1**.
3. Click **Fire in the office**. Which design survives when three sticks were in one building?

**What happened:** 3 of 5 beats a single stick on **both** counts. 5 of 5 is very hard to steal and very easy to lose. And a fire ignores your sums if the sticks sit together.

**Check yourself**
- Why does 5 of 5 worry an architect? **Answer:** One lost stick locks everyone out for good.
- The sums assume sticks are lost separately. When is that wrong? **Answer:** When they share something: a building, a bag, a manager, a bad batch.

**Discuss**
- Write one page: who cares, what must be true, your choice, and two options you rejected.
- The company grows to 5,000 staff in three countries. Which decisions survive? What would you buy instead?

**In this app:** You make this choice each time you create a **vault**. <!-- lab: quorum -->

**At full scale:** This is ordinary architecture work: needs you can test, a decision with reasons, a control for each risk, evidence that it works, and someone who accepts what's left.

**Where the model breaks:** The chances use made-up figures: 1 in 10 for losing a stick, and 1 in 10 for a theft, with no link between sticks.

## 16. Mind the gap
<!-- lesson: Think it through | gap | 15 | Air gaps, safes and physical security -->

**The idea:** An **air gap** means a computer isn't connected to any network. Someone claims: "Our secrets are safe. They're on sticks in a safe, and the PC that opens them has never been online."

**Guess first:** What is the likeliest way malware reaches that PC?
- Through the air, by radio
- On a USB stick
- It can't
<!-- answer: 2 -->

**Watch**
1. The PC on the right has never been on a network. That's an air gap.
2. Files still have to get in and out somehow.
3. The stick that carries them can carry malware too.
4. So the stick is the thing to guard.

![A PC with no network. Sticks cross the gap by hand.](manual/lab-gap.png)

[Watch it as a short narrated video](docs/video/gap.mp4), or press **Play** in the app.

**Try it**
1. Follow one stick through its life. For each stage, say who could touch it and what it touches.
2. Click **Show one answer**, then move to the next stage.

**Cards**
- It arrives in the post. **Answer:** The seller, the courier and the post room have all touched it. Check the seal and the serial number.
- Someone writes files to it. **Answer:** Whatever is on that PC can come along too.
- It goes in the safe. **Answer:** Who has the code? Who knows it's there? Write both down.
- Six months later, it comes out. **Answer:** Check which PC it's going into, and what else is plugged in.
- The PC needs an update. **Answer:** Something has to cross the gap. Check it on the way in, every time.
- The stick is worn out. **Answer:** Deleting isn't enough. Destroy it, and record who did.

**What happened:** The gap is only as good as whatever crosses it, and here **the sticks cross it**. Stuxnet [showed that an air gap can be beaten](https://dfrws.org/wp-content/uploads/2026/04/DFRWS_USA_2026_Camera_Ready_Paper_58.pdf).

**Check yourself**
- What does being offline protect against? **Answer:** Attacks over the network, including most ransomware.
- What does it make worse? **Answer:** Updates, checks, speed, and noticing that something was stolen.

**Discuss**
- One very good safe, or five ordinary drawers in five towns?
- Fire, flood, burglary, a lost safe code: which does 3 of 5 in different places help with?

**In this app:** Unplugged sticks are offline. The PC you plug them into probably isn't. <!-- lab: thief -->

**At full scale:** NIST tells industrial sites to [own, label, lock up and scan every stick](https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.1334.pdf). The NCSC says to keep [at least one backup offline at any time](https://www.ncsc.gov.uk/sites/default/files/2026-07/Offline-backups-in-an-online-world.pdf).

**Where the model breaks:** The PC running this app is probably online, so there's no air gap unless you make one.

## For teachers

### Running a session

- **On a projector:** click **Larger text** on the Learn tab. The animations are read aloud, so connect the speakers or click **Turn sound off**. With real sticks, **Stick switches** takes one away without anyone having to reach for it.
- Use made-up secrets and names. Leaving the simulation deletes its files.
- Ask people to **predict before they click**. Being wrong is the memorable part.
- With real DT5000 sticks, use a spare PC and a throwaway password, and label the sticks.
- Let the group argue. Most of the questions under **Discuss** have no single right answer.
- Come back to **Check yourself** a week later. Remembering again is what makes it stick.

### From sticks to systems

| On the table | In industry | What changes with scale |
| --- | --- | --- |
| K of N sticks | Key ceremonies, hardware security modules | Identity checks, approved hardware, audit |
| Sticks in different places | Sites, regions and suppliers | Shared causes of failure are harder to spot |
| Change the key | Planned key rotation | Thousands of keys, with no downtime |
| A record the sticks vouch for | Central logs, transparency logs | Signatures, trusted time, volume |
| A stick being rebuilt | Storage arrays and cloud storage | Rebuilds that take hours or days |
| Refreshing old sticks | Media refresh and archive migration | Formats and suppliers disappear too |
| A 2-of-3 escrow vault | Software escrow and exit plans | Contracts, law and independent agents |

**The principle carries over. The tool doesn't.** This is an experiment for learning, so use proven products for the real thing. For another good exercise, read [what we already know is wrong with it](SECURITY.md) and find something we missed.

### Why the labs look like this

Each one is short and goes at your pace, because people [remember more from small steps](https://link.springer.com/article/10.1007/s10648-018-9456-4). You guess first, because [a wrong guess helps the right answer stick](https://pubmed.ncbi.nlm.nih.gov/37640836/). Pictures sit beside words, and each lab ends with questions to answer from memory, as [this guide for teachers](https://ies.ed.gov/ncee/WWC/Docs/PracticeGuide/20072004.pdf) suggests.

### Reusing them

These labs are independent. They aren't exam material, and no certification body or standards organisation is involved. They sit happily beside any security or architecture course. You may reuse and adapt them under the [MIT licence](LICENSE).

**Ran one? Improved one?** [Tell us](https://github.com/Miccy-D/sticky-mcstickface/issues). New labs are very welcome, and see [How to help](CONTRIBUTING.md).
