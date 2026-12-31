<p align="center"><img src="docs/art/serious.png" alt="Not just for games. No one person holds the key." width="100%"></p>

# Serious uses

Treasure hunts are the fun side. Underneath, a vault does something security teams have wanted for decades: **it makes sure no one person can open a secret alone, and no one lost stick can destroy it.**

> [!WARNING]
> **Read [the limits](#the-limits) before you rely on this.** The vault encryption has not been independently reviewed or certified. Use it to learn, to rehearse, or as an extra layer beside something proven. Don't make it the only way back into anything that matters.

- [What a vault gives you](#what-a-vault-gives-you)
- [Where it fits](#where-it-fits)
- [Set up a break-glass kit](#set-up-a-break-glass-kit)
- [Keys and ageing encryption](#keys-and-ageing-encryption)
- [Where arrays fit](#where-arrays-fit)
- [The limits](#the-limits)

## What a vault gives you

A vault needs any K of its N sticks. Those two numbers set two different protections:

- **K is how many people must agree.** With K at 3, two people acting together get nothing.
- **N minus K is how many sticks you can lose.** With 3 of 5, two can burn, break or go missing.

| Security idea | How a vault helps | What it doesn't do |
| --- | --- | --- |
| **Split knowledge** | NIST describes [splitting a key into shares](https://csrc.nist.gov/glossary/term/split_knowledge) so that fewer than K shares reveal nothing about it, except possibly its length. A vault uses Shamir's scheme, which is designed to do this. | Protect the key once the vault is open |
| **Two or three person control** | Give each person one stick and nobody can open it alone. NIST gives [the two-person rule](https://csrc.nist.gov/glossary/term/separation_of_duty) as an example of separation of duty. | Prove who was in the room, or stop one person collecting K sticks |
| **No single point of failure** | Any K sticks work, so there is no master stick to lose. | Save you if too many go. There is no recovery |
| **Separate places** | Pieces can sit in different safes, buildings or towns. | Work without bringing K of them to one PC |

## Where it fits

| Use | What goes in | A sensible start |
| --- | --- | --- |
| **Emergency admin access** ("break glass") | The password and recovery codes for an emergency admin account | 2 of 3, or 3 of 5 for a larger team |
| **Backup recovery key** | The key or passphrase that decrypts your backups | 3 of 5, with two held off site |
| **Root or signing key** | An offline copy of a private key and the notes to restore it | 3 of 5 |
| **Handover of a small business** | Where things are, who to call, how to get in | 2 of 3: owner, deputy, solicitor |
| **Family papers** | A will's location, account list, instructions | 2 of 3 or 3 of 5 |
| **Teaching** | A harmless secret | 3 of 5, so a class can watch 2 fail and 3 work |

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
6. Record the stick's serial number, bag number, holder, place and date. Store the sticks' password separately from the sticks.

**Every three months, or after someone leaves**

- Check each bag and holder against the record.
- Bring the sticks together, open the vault and run **Check and repair**. Old sticks fail quietly on a shelf.
- If a stick is lost, replace it, then use **Change the key**.

**After using it in an emergency**

- Change the secret itself, such as the account's password. Everyone present may have seen it.
- Put the new secret in with **Edit**, reseal, and write down who opened it, when and why.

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

## The limits

- **Not reviewed or certified.** No independent expert has checked the design or the code, and the app has no FIPS 140 validation. If a regulator, auditor or contract sets your requirements, use an approved product.
- **One PC sees everything.** When a vault opens, the whole secret is on that computer. Malware there, or the person at the keyboard, can copy it. Splitting protects a secret in storage, not in use.
- **Sticks, not people.** The app doesn't know who is holding a stick. One person who collects K sticks and knows their password can open the vault.
- **The password isn't a separate control.** The app uses one shared password for all sticks, so treat it as a lock on the drawer. The split is what matters.
- **No trustworthy audit trail.** The activity log is a local file that can be changed or deleted. Keep your own signed record.
- **Whoever makes the vault has seen the secret.**
- **Old hardware.** These sticks are past their best. Test them, keep spares, and keep another route.
- **The app isn't signed**, so Windows can't confirm who made it.

**Can you help close these gaps?** A review of `src/Core/Vault.cs` and `src/Core/Sharing.cs` would do the most good. Start with [the roadmap](ROADMAP.md).
