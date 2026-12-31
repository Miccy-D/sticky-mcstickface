![Serious ideas, small sticks. No one person holds the key. No one loss destroys it.](docs/art/serious.png)

# Serious ideas, small sticks

Treasure hunts are the fun side. Underneath, a vault shows an idea security teams have relied on for decades: **no one person can open a secret alone, and no one lost stick can destroy it.**

> **This is an experiment for learning, not a security product.** It hasn't been independently reviewed or certified. Use this guide to understand and rehearse the ideas with made-up secrets, then use proven products for real ones. Read [the limits](#the-limits) and [the known weaknesses](SECURITY.md).

**Teaching or training?** [The labs](LABS.md) turn all of this into exercises, using its free simulation.

- [What a vault gives you](#what-a-vault-gives-you)
- [Where it fits](#where-it-fits)
- [Set up a break-glass kit](#set-up-a-break-glass-kit)
- [Code escrow](#code-escrow)
- [Provenance and chain of custody](#provenance-and-chain-of-custody)
- [How long to trust a stick](#how-long-to-trust-a-stick)
- [Retention and legal holds](#retention-and-legal-holds)
- [Keys and ageing encryption](#keys-and-ageing-encryption)
- [Where arrays fit](#where-arrays-fit)
- [The limits](#the-limits)

## What a vault gives you

A vault needs any K of its N sticks. Those two numbers set two different protections:

- **K is how many people must agree.** With K at 3, two people acting together get nothing.
- **N minus K is how many sticks you can lose.** With 3 of 5, two can burn, break or go missing.

**Split knowledge**
- **It helps:** NIST describes [splitting a key into shares](https://csrc.nist.gov/glossary/term/split_knowledge) so that fewer than K shares reveal nothing about it, except possibly its length. A vault uses Shamir's scheme, which is designed to do this.
- **It doesn't:** protect the key once the vault is open.

**Two or three person control**
- **It helps:** Give each person one stick and nobody can open it alone. NIST gives [the two-person rule](https://csrc.nist.gov/glossary/term/separation_of_duty) as an example of separation of duty.
- **It doesn't:** prove who was in the room, or stop one person collecting K sticks.

**No single point of failure**
- **It helps:** Any K sticks work, so there is no master stick to lose.
- **It doesn't:** save you if too many go. There is no recovery.

**Separate places**
- **It helps:** Pieces can sit in different safes, buildings or towns.
- **It doesn't:** work without bringing K of them to one PC.

## Where it fits

- **Emergency admin access** ("break glass"): the password and recovery codes for an emergency admin account. **Try 2 of 3, or 3 of 5 for a larger team.**
- **Backup recovery key**: the key or passphrase that decrypts your backups. **Try 3 of 5, with two held off site.**
- **Root or signing key**: an offline copy of a private key and the notes to restore it. **Try 3 of 5.**
- **Handover of a small business**: where things are, who to call, how to get in. **Try 2 of 3: owner, deputy, solicitor.**
- **Family papers**: a will's location, account list, instructions. **Try 2 of 3 or 3 of 5.**
- **Code escrow**: a backup copy of source code that no one party can open alone. **Try 2 of 3: supplier, customer, neutral party.** [More below](#code-escrow).
- **Teaching**: a harmless secret. **Try 3 of 5, so a class can watch 2 fail and 3 work.**

Emergency access is a good match for the idea. Microsoft advises keeping emergency account credentials in [secure, fireproof safes in separate locations](https://learn.microsoft.com/en-us/entra/identity/role-based-access-control/security-emergency-access). The UK's NCSC says only authorised people should have access to them, and that access should be [monitored and audited](https://www.ncsc.gov.uk/files/ncsc-principles-for-secure-privileged-access-workstations--paws-.pdf). A vault helps with the first. The second is up to you.

**Choosing the numbers**

- **Never choose K = N** for recovery. One dead stick would lock everyone out. The app warns you.
- **Don't choose K = 2 if two holders are close colleagues** who could easily act together.
- **Plan for absence.** Holidays and illness count as missing sticks.
- **Need one person from each of two teams?** A vault treats every stick the same, so any K will do. Instead, put a password-protected file in one team's vault and its password in the other's.

## Set up a break-glass kit

**Before you start:** agree who may open it, what counts as an emergency, and who must be told. Choose a clean PC. The app works offline for vaults, so disconnect it from the network.

1. Run a **Full check** on every stick. Leave out any that fail.
2. Make the vault with at least two people watching. Put in the secret, plus plain instructions for using it. Keep secrets out of the vault's name, because anyone who can log in to one stick can read it.
3. Open it once with exactly K sticks, then with a different set of K.
4. Remove any unencrypted original the way your policy requires. **Keep one other recovery route.**
5. Put each stick in a numbered, tamper-evident bag. Give each to a different person or safe.
6. Choose **More** > **Record**, start a record and add a **Deposit**. Then add a **Handover** for each stick with its serial number, bag number, holder and place. Store the sticks' password separately from the sticks.

**Every three months, or after someone leaves**

- Check each bag and holder against the record.
- Bring the sticks together, open the vault and run **Check and repair**. Old sticks fail quietly on a shelf.
- If a stick is lost, replace it, then use **Change the key**.

**After using it in an emergency**

- Change the secret itself, such as the account's password. Everyone present may have seen it.
- Put the new secret in with **Edit**, reseal, and write down who opened it, when and why.

## Code escrow

**The problem:** a customer depends on a supplier's software. If the supplier fails, the customer needs the source code. Until then, the supplier doesn't want to hand it over. The usual answer is [an independent agent](https://en.wikipedia.org/wiki/Source_code_escrow) who holds it and releases it on agreed conditions.

**Where a vault fits:** make a **2 of 3** vault and give one stick each to the supplier, the customer and a neutral party. Nobody can open it alone, and one lost stick doesn't lose the code.

> **Try it with a pretend deposit first. If you ever use it for more, make it a second, short-term copy, never the main one.** Old flash sticks are poor long-term storage. Keep the main deposit with a professional agent or on storage meant for the job.

**What to put in**
- The source with its history, as one file: `git bundle create product.bundle --all`
- Build scripts, exact tool versions, and copies of the dependencies you are allowed to share.
- Setup notes, licences, and a list of components (an SBOM).
- How to get any keys the build needs. Don't leave live passwords in it.

**Make the deposit**
1. On a clean, offline PC, **build the product using only the deposit**. A receipt proves something arrived. [Only a build shows it's complete and works](https://www.escode.com/software-escrow/testing-and-verification/).
2. Make the vault with all three parties watching.
3. Start a **Record** and add a **Deposit**. Put the version and the build result in the note.
4. Give each party the record file and its fingerprint, then add a **Handover** for each stick.
5. Agree dates for the next check, refresh and new version, and who does them.

**If it's needed:** two parties bring their sticks, add a **Check** to show the files still match, then add a **Release** saying which condition was met and who agreed.

**What it can't do**
- Decide whether the release conditions are met. That needs a written agreement, and legal advice.
- Stop two of the three opening it early.
- Replace an escrow agent where a contract or regulator expects one. The PRA [lists escrow as one option](https://www.prarulebook.co.uk/guidance/supervisory-statements/ss02-21-outsourcing-and-third-party-risk-management) for keeping a service going when a supplier fails, but [doesn't require it](https://www.bankofengland.co.uk/-/media/boe/files/prudential-regulation/consultation-paper/2021/march/ps721).

## Provenance and chain of custody

**Provenance** is where something came from. **Chain of custody** is who has held it since. A **record** helps with both. Open it from a vault's **More** menu.

| Entry | What it does |
| --- | --- |
| **Deposit** | Reads every file and notes its SHA-256, a fingerprint that changes if the file does |
| **Check** | Reads them again and names anything changed, missing or added since the last deposit |
| **Handover** | Who passed what to whom, and why |
| **Release** | Why it was opened or given out, and who agreed |
| **Note** | Anything else, such as a safe or bag number |

**How changes show up**
- Each entry's hash includes the one before it, so changing an old entry breaks every entry after it.
- Someone could still rewrite the whole file, or cut off its end. So each of the vault's sticks keeps the hashes too. With the sticks in different hands, **a rewritten record won't match them**.
- You also get one short fingerprint to send to someone else. NIST likewise advises [storing hashes apart from the evidence](https://nvlpubs.nist.gov/nistpubs/ir/2022/NIST.IR.8387.pdf), out of reach of whoever holds it.

![This record has been cut short, and the sticks remember what is missing.](manual/record-cut.png)

**Useful for**
- **Software releases:** what was released, when, and proof it hasn't changed since. It can't prove how it was built. That is a job for [build provenance](https://slsa.dev/spec/v1.2/build-provenance).
- **Photos, research data and designs:** what existed when you made the deposit, going by the PC's clock.
- **Practising evidence handling.** Don't use it for real evidence. Courts and employers have their own rules and approved tools.

**What to write down:** what it is, who handled it, when, where, why, and who authorised it. Add serial and bag numbers.

### Would a blockchain be better?

**Mostly no, but its best idea is already here.** Linking each entry to the last is the part of a blockchain that shows tampering. The rest exists so that many strangers can agree without trusting anyone. NIST says blockchains suit [many participants with no trusted third party](https://nvlpubs.nist.gov/nistpubs/IR/2018/NIST.IR.8202.pdf), and that they can't tell whether what was typed in was true.

For a few people who know each other, a network would add cost and upkeep. Sticks held by different people do a similar job with no network.

**What would help is proof of time.** The record trusts the PC's clock. Sending just the fingerprint to a [trusted timestamp service](https://www.rfc-editor.org/rfc/rfc3161), or to a public blockchain through [OpenTimestamps](https://opentimestamps.org/), would show it existed by a certain date without revealing the files. You can do that by hand now. An optional button is on [the roadmap](ROADMAP.md).

### Check a record without the app

A record is a text file, so nobody has to trust this app to check it. With Python installed, save this as `check.py` and run `python check.py "My record.stickyrecord"`:

```python
import hashlib, sys
lines = open(sys.argv[1], "rb").read().split(b"\n")
assert lines[0] == b"STICKY-RECORD-1" and lines[-1] == b"", "Not a whole record"
last = b"0" * 64
for number, line in enumerate(lines[1:-1], 1):
    kept, text = line[:64], line[65:]
    last = hashlib.sha256(last + b"\n" + text).hexdigest().encode()
    assert kept == last, f"Entry {number} has been changed"
print("Intact. Fingerprint:", last.decode())
```

Then compare the fingerprint with one you kept elsewhere. Without that, a complete rewrite would still pass.

## How long to trust a stick

Flash memory slowly loses data when it has no power. NIST doesn't recommend it for [long unpowered storage](https://nvlpubs.nist.gov/nistpubs/ir/2022/NIST.IR.8387.pdf). The usual test for computer SSDs asks a fully worn drive to hold its data for only [one year without power at 30°C](https://www.jedec.org/sites/default/files/docs/JESD218.pdf). That test wasn't written for USB sticks, and nothing here tells you how a DT5000 compares.

**Don't plan from MTBF.** Mean time between failures describes [how often random failures happen across many drives](https://www.atpinc.com/blog/ssd-endurance-specification-lifespan). It leaves out wear, and it can't say how long one stick will last or hold its data.

**A cautious routine.** These intervals are our suggestion, not a standard:

| When | What to do |
| --- | --- |
| **Every 3 months** | Bring the sticks together, run **Check and repair**, then add a **Check** to the record |
| **Every 12 months** | **Refresh:** choose **More** > **Change the key**. It writes every piece again and checks it. Then add a **Check** |
| **After any error, or a failed health check** | Replace that stick, then refresh |
| **At a date you set in advance** | Retire the whole set and move to new sticks, even if they all seem fine |

- **Reading isn't refreshing.** Plugging a stick in, or checking it, doesn't write the data again. A refresh does.
- **Don't refresh too often.** Each rewrite uses a little of the stick's life.
- **Keep them cool and dry**, and mix batches if you can. Sticks made and used together may fail together.
- **Refreshing needs every stick**, and room on each for both versions. Keep the main copy until it has finished.

## Retention and legal holds

Some material must be kept for a set time. Some must be deleted after it. A legal hold overrides both.

- **Retention period:** how long you keep something, and why. For personal data in the UK, you [mustn't keep it longer than you need](https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/data-protection-principles/a-guide-to-the-data-protection-principles/storage-limitation), and being offline on a stick doesn't exempt it.
- **Legal hold:** an instruction not to destroy material that may matter to a claim or inquiry. In England and Wales, documents must be preserved [as soon as litigation is contemplated](https://www.justice.gov.uk/courts/procedure-rules/civil/rules/part31/pd_part31b), even if your retention policy would delete them.

**For now, use a Note in the record** for the keep-until date, the reason, and who can approve deletion. If a hold starts, add a note saying who ordered it and what it covers. Add another when it ends.

**Watch out for these**
- **The app doesn't enforce a hold.** Edit, Change the key and Delete still work.
- **Under a hold, ask before changing anything**, even to refresh a stick. Refreshing deletes the old version, and editing changes the contents. You may need to preserve the original sticks and work from copies.
- **When time is up, find every copy.** Deleting a vault only reaches sticks that are plugged in, and deleted pieces aren't wiped. Remember the main copy, saved copies, and the record itself, because it holds names.
- **Take advice.** These rules depend on your country, contract and type of data.

## Keys and ageing encryption

**A second layer.** A DT5000 encrypts itself in hardware, and that can't be upgraded. The vault adds its own encryption on top. If the stick's protection were broken one day, someone with fewer than K sticks still shouldn't be able to read the vault. Someone with K could.

Standards do age. In September 2026, NIST moved [every FIPS 140-2 certificate to its historical list](https://csrc.nist.gov/projects/fips-140-3-transition-effort). That [isn't a sign the products are broken](https://cloud.google.com/security/compliance/fips-140-validated), but it does show why it helps to have a layer you can replace.

**Changing the key works today.** With all of a vault's sticks plugged in, choose **More** > **Change the key**. The app writes a complete new version with a new random key, checks it, then deletes the old one.

- **Pieces on old or lost sticks stop counting towards it.** They belong to the old version and can't be mixed with the new one.
- **It can't undo the past.** Someone who already has K old pieces, or a copy of the files, still has them. If a secret may have been seen, change the secret as well.
- Old pieces are deleted, not wiped.

**Changing the algorithm is planned, not built.** Vaults use AES-256-GCM, Shamir's scheme and Reed-Solomon, and there is no choice of algorithm yet. Each vault carries a format number, so a later version could read the old format and write a newer one, using the same safe steps as a key change. See [the roadmap](ROADMAP.md).

## Where arrays fit

**Arrays keep files available. They don't keep them secret.** RAID 1, 5 and 6 carry on when a stick fails, which removes one single point of failure. There is no split key and no need for people to agree: anyone at the PC while it runs can read everything.

An array is also not a backup. If a file is deleted or damaged by a program, every stick agrees that it's gone.

**Need both?** Keep working files on an array, and keep the secrets that protect them in a vault on other sticks.

## From RAID to the cloud

**RAID works inside one computer. Bigger systems use the same three moves across many.** The [Pull a disk](LABS.md#13-pull-a-disk) lab lets you try the small version.

| Move | On your sticks | At scale | What you gain | What you don't |
| --- | --- | --- | --- | --- |
| **Split it** | Stripe (RAID 0) | Sharding | Room and speed | Safety. Lose one part and that data is gone |
| **Copy it** | Mirror (RAID 1) | Replicas and CDNs | Survival, and copies closer to people | Room. Every copy takes full space |
| **Add spare pieces** | RAID 5 and 6 | Erasure coding | Survival, for less space than copying | Simplicity. Rebuilding takes time and work |

### Sharding: too big for one machine

A database is split by a **shard key**, such as a customer number, and each server looks after [its own share of the data](https://www.mongodb.com/docs/manual/sharding/). That spreads out the storage and the work.

Splitting alone makes nothing safer. More machines mean more chances for one to fail, and each failure takes its share with it. So real systems combine two of the moves: split first, then copy each part. MongoDB, for example, says that [every shard must be a set of replicas](https://www.mongodb.com/docs/manual/core/sharded-cluster-shards/).

**The architect's question:** what do you split by? Choose badly and one server gets most of the traffic while the others sit idle.

### CDNs: copies close to people

A **content delivery network** [keeps copies of web content near the people who want it](https://www.cloudflare.com/learning/cdn/what-is-a-cdn/). If the nearest server doesn't have a copy, [it fetches one from the original](https://www.cloudflare.com/en-gb/learning/cdn/glossary/edge-server/) and keeps it for the next person.

It looks like a mirror, but the aim is different. RAID 1 keeps every copy the same, all the time, so that you survive a failure. A CDN accepts that a copy may be slightly out of date in return for speed. And the original still matters: a CDN [doesn't replace the place where your site is hosted](https://www.cloudflare.com/learning/cdn/what-is-a-cdn/).

**The architect's question:** how old can a copy be before it causes harm? A logo can be a day old. A bank balance can't.

### Erasure coding: RAID across a building

Backblaze describes storing each file as [17 pieces plus 3 spare ones, on 20 separate machines](https://www.backblaze.com/blog/vault-cloud-storage-architecture/). Any 17 rebuild it, so three machines can be down at once. Three full copies would survive only two losses, and take far more space.

This app's vaults use the same family of maths. The difference is the encryption key, which is split as well, so too few pieces don't just fail to rebuild the file. They tell you nothing about what's in it.

### Three things that stay true at any size

- **None of these is a backup.** Delete something and the change reaches every copy, shard and spare piece.
- **Failures aren't always separate.** Ten copies in one building share one fire.
- **"Shard" has two meanings.** In a database it's a different slice of the data. In erasure coding it's a piece of one file. Ask which one people mean.

## The limits

- **It's a learning experiment.** [Known weaknesses](SECURITY.md) lists what we already know is wrong with it.
- **Not reviewed or certified.** No independent expert has checked the design or the code, and the app has no FIPS 140 validation. If a regulator, auditor or contract sets your requirements, use an approved product.
- **One PC sees everything.** When a vault opens, the whole secret is on that computer. Malware there, or the person at the keyboard, can copy it. Splitting protects a secret in storage, not in use.
- **Sticks, not people.** The app doesn't know who is holding a stick. One person who collects K sticks and knows their password can open the vault.
- **The password isn't a separate control.** The app uses one shared password for all sticks, so treat it as a lock on the drawer. The split is what matters.
- **A record shows changes, not truth.** A [record](#provenance-and-chain-of-custody) reveals later tampering, but names and times are only what was typed and what the PC's clock said. Entries aren't signed. The activity log is an ordinary file that can be changed or deleted.
- **No reminders yet.** The app won't tell you when a check, refresh, retention date or legal hold is due. Put those in a calendar that someone owns.
- **Whoever makes the vault has seen the secret.**
- **Old hardware.** These sticks are past their best. Test them, keep spares, and keep another route.
- **The app isn't signed**, so Windows can't confirm who made it.

**Can you help close these gaps?** A review of `src/Core/Vault.cs` and `src/Core/Sharing.cs` would do the most good. Start with [the roadmap](ROADMAP.md).
