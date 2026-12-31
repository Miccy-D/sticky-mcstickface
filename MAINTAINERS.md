# Who can change this project

Anyone can help. Very few people can change what others download, and nobody gets there quickly. This page says how trust is earned here, and what protects the project if trust is misplaced.

It isn't personal. In 2024, someone spent [more than two years being genuinely helpful](https://research.swtch.com/xz-timeline) to a small project called xz, became a maintainer, and then hid a back door in it.

## Roles

| Role | Can do | GitHub access |
| --- | --- | --- |
| Helper | Report, suggest, run labs, translate, send pull requests | None needed |
| Triager | Label, sort and close issues | Triage |
| Reviewer | Review changes in an area they know. Their review is advice | Triage |
| Maintainer | Approve and merge other people's changes | Write |
| Owner | Change settings and publish releases | Owner |

Most people never need more than the first row, and their work counts just as much.

## What we look for

**To triage:** a few useful contributions over at least a month, and kind, clear replies to beginners.

**To review:** about three months of good work in one area, and a record of explaining problems well.

**To become a maintainer,** all of these:

- At least six months of steady work here that others can look back at.
- Careful reviews of other people's changes, not only code of their own.
- Says what they haven't tested, and owns up to mistakes.
- Follows [the rules](CONTRIBUTING.md#sending-code) without being chased, above all those on passwords, formatting and data loss.
- Talks to people well, including when they disagree.
- Uses two-factor sign-in, with a passkey or security key if they can.
- Tells us about anything that could pull them two ways, such as working for a drive maker.
- Has spoken with the owner at least once, by voice or video if both are comfortable with that.

**A real name isn't required.** This project's owner uses a pseudonym. A pseudonym with a long, visible history is worth more than a name with none. We won't ask for identity documents.

These are the least we'd expect, not a promise. A role is offered when the project needs it.

## Warning signs

Any one of these can be innocent. Together, slow down.

- Asking for access early, or often.
- Pressure to hurry, or strangers turning up to complain that things are too slow.
- Vague "urgent security fixes" with no details.
- Changes that are hard to read, or files nobody can explain. The xz back door was [hidden in test files](https://research.swtch.com/xz-timeline).
- Turning off a test or a warning to make something pass.
- Wanting to talk privately about something that could be public.

**The answer to pressure is no, or not yet.** It's fine for this project to be slow.

## What protects the project

- Nobody pushes to `main`. Every change is a pull request, with tests.
- Nobody merges their own change once there is someone else to review it.
- Changes to encryption, passwords, build files or releases need the owner's review, and more time.
- Pull requests can't include built programs or files that can't be explained.
- Only the owner publishes releases.
- New dependencies need a reason.
- Access is checked every six months. Unused access is removed, with thanks, and can come back.

## If something goes wrong

If an account may have been taken over, access is removed first and questions come second. Recent changes and releases are then checked, and people are told plainly what happened. Report concerns privately with **Security** > **Report a vulnerability**.

## If the owner disappears

The licence lets anyone copy the project and carry on under another name. Please don't hand control to someone only because they offered.

## Where it stands today

There is one owner and no other maintainers. **So nobody else has to approve the owner's changes.** Finding a second careful reviewer matters more than finding more coders. If that might be you, start with [an open issue](https://github.com/Miccy-D/sticky-mcstickface/issues).

This list was checked against [advice from OpenSSF and OpenJS](https://openssf.org/blog/2024/04/15/open-source-security-openssf-and-openjs-foundations-issue-alert-for-social-engineering-takeovers-of-open-source-projects/).
