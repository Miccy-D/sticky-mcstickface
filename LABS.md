# Learner's Edition: security ideas you can hold

Reading that "three of five key holders must be present" is one thing. Watching two sticks fail, then plugging in a third and seeing the files appear, is another.

These labs use a few USB sticks, real or simulated, to show ideas that large organisations use at a much bigger scale. They suit security and enterprise architecture teaching, team exercises, or an hour of curiosity.

**You need:** one Windows PC and the free demo. No sticks, no Linux and no real secrets. This is a learning experiment, not a security product. [Download and unblock the zip](README.md#download-and-unblock), extract it, then double-click **Try the demo**. Click **Unplug or plug in** at the top to pull sticks out and put them back.

![In the demo, unplug too many sticks and the vault stops opening.](manual/demo-lab.png)

| Lab | Idea | Time |
| --- | --- | --- |
| [1. Quorum](#1-quorum) | Split knowledge, no single point of failure | 10 min |
| [2. What a thief gets](#2-what-a-thief-gets) | Confidentiality of one lost piece | 5 min |
| [3. Someone leaves](#3-someone-leaves) | Recovery, revocation and changing keys | 15 min |
| [4. Rewrite history](#4-rewrite-history) | Tamper evidence and witnesses | 15 min |
| [5. Has it changed?](#5-has-it-changed) | Integrity checks | 10 min |
| [6. Pull a disk](#6-pull-a-disk) | Resilience, and why RAID isn't backup | 10 min |
| [7. One letter changes everything](#7-one-letter-changes-everything) | Hashing and the avalanche effect | 10 min |
| [8. Two texts, one hash](#8-two-texts-one-hash) | Collisions, and why algorithms retire | 15 min |
| [9. The 2am call](#9-the-2am-call) | Break glass, separation of duties | 30 min |
| [10. Choose K and N](#10-choose-k-and-n) | Architecture trade-offs | 30 min |
| [11. Mind the gap](#11-mind-the-gap) | Air gaps, safes and physical security | 20 min |

The times are guesses. Tell us what they really were.

## 1. Quorum

**Do**
1. On **Vaults**, click **New vault**. Add the sample files, choose five sticks, and set any **3** to open it.
2. Open it. Then unplug one of its sticks, and another. Try to open it each time.
3. Unplug a third.
4. Plug one back in.

**See:** it opens with five, four and three. With two it doesn't, and any third stick will do.

**Discuss**
- Who should hold the sticks? What if three of them share an office, or a manager?
- Two sticks are lost and nobody noticed. How would you find out before the third?

**At full scale:** HashiCorp Vault splits its unseal key the same way, with [five shares and a threshold of three by default](https://developer.hashicorp.com/validated-designs/vault/installation-guide/vms/detailed-design). The backup key for the internet's DNS root is [split five of seven](https://www.iana.org/dnssec/procedures/ksk-operator/20260921/KSK_Key_Management_Policy_v3.9.pdf), among people from separate organisations.

**Where the model breaks:** those systems use special hardware and check who people are. This app only sees sticks.

## 2. What a thief gets

**Do**
1. With the vault from lab 1, go to **Sticks** and click **Open** on one that holds a piece.
2. Look in the `StickyVault` folder. Open the piece in Notepad. Close it without saving.

**See:** the vault's name is readable among the nonsense. Its size and numbers are in there too, though not as plain text. File names and contents aren't.

**Discuss**
- The name is visible. What could "Q3 redundancies" give away by itself?
- What has the thief learned from knowing the vault exists?

**At full scale:** labels, file sizes and access times leak from encrypted systems too. That is metadata.

**Where the model breaks:** a real DT5000 also has its own password in front of this. The demo doesn't.

## 3. Someone leaves

**Do**
1. Make a new vault on four sticks, needing any **3**, so at least one stick is spare.
2. Unplug one of the four. That person has left and kept their stick.
3. Click **Replace missing stick** and rebuild the piece on the spare.
4. Plug the old stick back in. Read what the app says about it.
5. Unplug it again. Choose **More** > **Change the key**. Plug it back in once more.

**See:** after step 3 the old stick still counts. After step 5 it doesn't.

**Discuss**
- Restoring service and removing access were two separate jobs. Where does your organisation do the first and forget the second?
- The leaver might have copied three pieces last month. What does changing the key fix now? What else must change?

**At full scale:** this is joiners, movers and leavers, and it's why a leaver's shared secrets need replacing, not only their account closing.

## 4. Rewrite history

**Do**
1. On any vault, choose **More** > **Record** > **Start a new one**. Add a **Deposit**, then a **Handover** and a **Note**, with made-up names.
2. Click **Copy fingerprint** and paste it somewhere else.
3. Click **Show in folder**, close the record, and open the file in Notepad.
4. Change one letter of a name, save, then open the record again from the vault.
5. Undo that change. Now delete the whole last entry, which is one very long line, then save and look again.

**See:** the changed letter breaks that entry and everything after it. The deleted entry leaves a file that looks perfect by itself, but **the sticks remember more than the file does**.

**Discuss**
- An insider controls the PC and every stick. Who would notice? What if someone else had the fingerprint?
- The record says Ann handed it over. What proves it was Ann?
- [Would a blockchain help?](SERIOUS-USES.md#would-a-blockchain-be-better) Argue both sides.

**At full scale:** public certificate logs use [append-only, hash-linked records](https://www.rfc-editor.org/info/rfc9162/) that outsiders can check. Security logs are sent to a separate system for the same reason: whoever broke in shouldn't be able to edit them.

**Where the model breaks:** entries aren't signed, and the PC's clock is trusted.

## 5. Has it changed?

**Do**
1. With a **Deposit** in the record, add a **Check**. It should match.
2. Close the record. Choose **Edit** on the vault, add files, remove one, and save.
3. Add another **Check**.

**See:** the record names what was added and what went missing.

**Discuss**
- The change was allowed. How does the record tell a permitted change from a bad one? (It doesn't. What would?)
- How often should you check, and who reads the result?

**At full scale:** file integrity monitoring, software supply chain checks and evidence handling all start with a trusted earlier fingerprint.

## 6. Pull a disk

**Do**
1. On **Arrays**, make a **RAID 5** array from four sticks.
2. Unplug one. Read the warning. Plug it back in and watch it rebuild.
3. Unplug one, then another.

**See:** one failure is survived, and two aren't. The time spent rebuilding is time without a safety net.

**Discuss**
- Someone deletes the wrong folder on a healthy array. How many good copies are there now?
- Which matters more for this system: how much data you can lose, or how long you can be down?

**At full scale:** cloud storage often uses [Reed-Solomon coding](https://www.sciencedirect.com/science/article/pii/S0167739X24004862) across many machines. This app's vaults use the same family of maths.

**Where the model breaks:** the demo only acts arrays out. With real sticks and WSL they are real Linux arrays.

## 7. One letter changes everything

**Do**
1. In the demo, click **Hash lab** at the top.
2. Before touching anything, guess: if you change one digit of "Pay Ann £100", how much of the hash changes?
3. Try it. Then try adding a space, or changing a capital.
4. Make both texts the same.

**See:** about half of the 256 bits flip, whatever you change and however small it is. The same text always gives the same hash. This is the **avalanche effect**.

![The Hash lab: one changed digit flips about half of the bits.](manual/hash-lab.png)

**Discuss**
- Why about half? What would it tell an attacker if a small change moved only a few bits?
- If both hashes match, what have you proved? What haven't you? (Not who wrote it, or when.)
- A hash isn't encryption. So can you work out "Pay Ann £100" from its hash? What if you knew it was a payment under £1,000?

**At full scale:** the same behaviour lets a bank, a software shop or a court notice a single changed byte in a huge file. Guessable inputs are also why passwords need slow, salted hashing, and not SHA-256 alone.

## 8. Two texts, one hash

**Do**
1. In the **Hash lab**, choose **First 16 bits**. There are 65,536 possible values. Guess how many tries it takes to find two texts that match.
2. Click **Find a collision**. Repeat with 24, 32 and 40 bits.
3. Look at the two blocks in **A hash that broke**.

**See:** 16 bits falls after about 300 tries, not 65,536. Each step of 8 bits takes about 16 times as many. Then two different blocks of data share one MD5 hash, and no guessing was needed.

**Discuss**
- It's the birthday puzzle: in a room of 23 people, two probably share a birthday, but probably not yours. Which of those two problems does an attacker need to solve?
- Someone checks only the first eight characters of a fingerprint, because it's quicker. Now you know how much work that saves a forger.
- Collisions must exist, because there are more possible files than hashes. So what does "secure" mean?
- Your organisation still uses an old algorithm in one forgotten place. How would you find it, and who would own the change?

**At full scale:** finding a collision by brute force takes about [half the hash's length in bits](https://csrc.nist.gov/projects/hash-functions), so 128 bits of work for SHA-256. MD5 is [no longer acceptable for signatures](https://www.rfc-editor.org/info/rfc6151/). SHA-1 fell in 2017, when researchers made [two different PDFs with the same hash](https://link.springer.com/content/pdf/10.1007/978-3-319-63688-7_19.pdf), and NIST wants it [gone by the end of 2030](https://www.nist.gov/news-events/news/2022/12/nist-retires-sha-1-cryptographic-algorithm).

**Where the model breaks:** shortening SHA-256 makes it weak in an easy, predictable way. MD5 and SHA-1 were broken by finding flaws, which is far harder to see coming.

## 9. The 2am call

A table-top exercise for five to eight people. Use a 3-of-5 vault holding a made-up emergency password.

**Roles:** five stick holders, one person who approves emergencies, one who keeps the record, and one attacker. With fewer people, double up, then ask which roles should never be held by the same person.

**The story:** the sign-in system is down and nobody can log in. Someone needs the emergency account.

**Play it,** then deal one of these every few minutes:
- One holder is on a plane.
- A holder says, "Just take my stick, I'm busy."
- A stick doesn't work.
- The caller sounds right but won't confirm who they are.
- The approver is the person asking.
- A solicitor's letter arrives: [preserve everything](SERIOUS-USES.md#retention-and-legal-holds).
- It's fixed. What has to happen before everyone goes to bed?

**Afterwards:** read the record aloud. Could someone who wasn't there follow it? What did people agree to that nobody wrote down?

## 10. Choose K and N

**The brief:** a small company wants to protect its backup recovery key. Design it, then defend it.

**Start with some numbers.** Suppose each stick has a 1 in 10 chance of being unavailable when needed, and separately a 1 in 10 chance of being stolen, with no link between sticks:

| Design | Chance you can open it | Chance a thief can |
| --- | --- | --- |
| 1 stick | 90% | 10% |
| 2 of 2 | 81% | 1% |
| 2 of 3 | 97.2% | 2.8% |
| 3 of 5 | 99.1% | 0.86% |
| 5 of 5 | 59.0% | 0.001% |

**See:** 3 of 5 beats a single stick on both counts. 5 of 5 is very hard to steal and very easy to lose.

**Now break the assumption.** Three sticks are in one building, and there's a fire. The sum was right and the design was wrong.

**Produce, on one page**
1. **Who cares, and about what?** Owner, IT, auditor, insurer.
2. **Requirements** you could test, such as "opens within four hours with any two people away".
3. **The decision:** K, N, who, where, and two options you rejected, with reasons.
4. **Controls and evidence:** for each risk, what reduces it and what proves it's working.
5. **What stays risky,** and who accepts it.
6. **Its life:** checks, refreshes, leavers, and retirement.

**Then scale it up.** The company now has 5,000 staff and three countries. Which decisions survive? Which parts would you buy instead?

## 11. Mind the gap

A discussion for any size of group. No app needed.

**The claim:** "Our secrets are safe. They're on sticks in a locked safe, and the PC that opens them has never been online."

**Follow one stick** through its life, and at each step ask who could touch it and what it touches:
1. It arrives in the post.
2. Someone writes files to it. Where did those files come from?
3. It goes in the safe. Who has the code? Who knows it's there?
4. Six months later, it comes out. Which PC? What else is plugged into that PC?
5. The PC needs an update. How does that get in without a network?
6. The stick is worn out. Where does it go?

**See:** the gap is only as good as whatever crosses it, and here the sticks are what crosses it. Stuxnet [showed that an air gap can be beaten](https://dfrws.org/wp-content/uploads/2026/04/DFRWS_USA_2026_Camera_Ready_Paper_58.pdf).

**Discuss**
- Offline protects against ransomware. What does it make worse? Think of updates, checks, speed and noticing a theft.
- Fire, flood, burglary, a lost safe code: which of these does 3 of 5 in different places help with?
- Would you rather have one very good safe, or five ordinary drawers in five towns?

**At full scale:** NIST's advice for industrial sites is to [own, label, lock up and scan every stick](https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.1334.pdf). The NCSC's is to keep [at least one backup offline at any time](https://www.ncsc.gov.uk/sites/default/files/2026-07/Offline-backups-in-an-online-world.pdf). You need both.

**Where the model breaks:** the PC running this app is probably online, so there's no air gap unless you make one.

## From sticks to systems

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

## Running a session

- Use made-up secrets and names. Closing the demo deletes its files.
- Ask people to **predict before they click**. Being wrong is the memorable part.
- With real DT5000 sticks, use a spare PC and a throwaway password, and label the sticks.
- Let the group argue. Most of these questions have no single right answer.

These labs are independent. They aren't exam material, and no certification body or standards organisation is involved. They sit happily beside any security or architecture course. You may reuse and adapt them under the [MIT licence](LICENSE).

**Ran one? Improved one?** [Tell us](https://github.com/Miccy-D/sticky-mcstickface/issues). New labs are very welcome, and see [How to help](CONTRIBUTING.md).
