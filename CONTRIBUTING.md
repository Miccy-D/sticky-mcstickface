# How to help

Thank you for looking. You don't need to be an expert, and you don't need a DT5000.

## Ways to start

- **Try the simulation** and say what confused you. This is genuinely useful.
- **Run a lab** from [the labs](LABS.md) with a class or colleague, and say where people got stuck.
- **Pick something from [the roadmap](ROADMAP.md).** Each part has a good first step.
- **Review the encryption** in `src/Core/Vault.cs` and `src/Core/Sharing.cs`. This would help most of all.
- **Correct the advice** in [Serious ideas, small sticks](SERIOUS-USES.md) if you work in escrow, records, audit or law.

**Want to do more?** [Who can change this project](MAINTAINERS.md) explains the roles, and how trust is earned.

[Open an issue](https://github.com/Miccy-D/sticky-mcstickface/issues) before writing much code, so nobody's time is wasted.

**Want to break it?** Please do. [Start with what we already know is wrong](SECURITY.md), which also says how to report something risky.

## Borrowing test sticks

One or two helpers may be able to borrow a few DT5000 sticks. Open a **Help build or test** issue saying what you'd test and which country you're in. **Never post your address, email or phone number in an issue.** If it goes ahead, we'll agree a private way to arrange it.

### Please be suspicious of them

You'd be plugging in USB sticks from a stranger off the internet, to test new code from the same stranger. Normally the right answer is no. If you still want to:

1. **Use a spare PC with nothing on it.** No personal files, saved passwords, work accounts or work network. Never use an employer's computer.
2. **Turn off AutoPlay** in Windows Settings before plugging anything in.
3. **Keep the PC offline** once the tools you need are installed.
4. **Check the parcel.** The serial numbers and marks should match the list you were sent privately. If they don't, or anything looks opened, don't plug them in.
5. **Watch what appears.** A DT5000 shows up as a CD drive and a removable disk. If Windows reports a new keyboard, mouse or network adapter, unplug it.
6. **Read the code, and build it yourself if you can.** If you use the download, check its SHA-256 against the release page first.
7. **Use made-up files and a throwaway password** that you use nowhere else.
8. **Wipe the PC afterwards**, before using it for anything else.

A virus scan is worth doing, but it can't show that a USB device's own software is safe.

### Looking after the sticks

- Expect to lose what's on them. A DT5000 locks after 10 wrong passwords and has to be formatted.
- Some may fail. That is useful to know, so please report it.
- Don't put real secrets on them, even briefly. Deleted files may be recoverable.

## Sending code

1. Fork the project and make a branch.
2. Run `dotnet run --project tests`. It needs the .NET 10 SDK and no sticks.
3. Keep each pull request to one change. Say what you tested, and what you couldn't.

**A few rules**
- Never add ways to guess, crack or bypass a password.
- Never format or repartition a drive.
- If something can lose data, explain it before it happens, ask first, and say how to avoid it.
- New features need to work in the simulation and be in the manual.
- Don't add a drive maker's files, or code that came from decompiling them.
- AI-assisted code is fine if you understand it, have tested it, and say so.

Contributions are shared under the [MIT licence](LICENSE).
