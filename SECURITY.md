# Security policy

## Supported versions

Only the [latest release](https://github.com/Baba0bab/DS4Windows/releases/latest) receives fixes.
Please update before reporting a problem.

| Version | Supported |
|---|---|
| Latest 4.x release | Yes |
| Older 4.x releases | No, update to the latest one |
| 3.x and earlier (upstream projects) | No |

## Reporting a vulnerability

Please **do not open a public issue** for a security problem.

Report it privately through GitHub instead: open the
[Security tab](https://github.com/Baba0bab/DS4Windows/security) of the repository and click
**Report a vulnerability**. Include:

- the affected version,
- what an attacker can do and under which conditions,
- the steps or a proof of concept to reproduce it.

DS4Windows is maintained in spare time: you will get an answer as soon as possible. Once a fix
is released, the advisory is published with credit to you, unless you prefer to stay anonymous.

## Scope

Examples of what is in scope:

- the update mechanism: downloading, checksum verification and silent installation of a release,
- the elevated helper that DS4Windows starts to enable or restart devices,
- the installer and the files it creates,
- the network listeners that you can turn on: the UDP server and the OSC control server.

Out of scope: problems in the ViGEmBus, HidHide or FakerInput drivers (report them to their
authors), and attacks that already require administrator rights on the PC.

## Verifying downloads

Download DS4Windows only from this repository's
[releases](https://github.com/Baba0bab/DS4Windows/releases). Each release lists the SHA-256
checksum of its files in `SHA256SUMS.txt`; see
[Verify a download](docs/installation.md#verify-a-download). The built-in updater performs this
check itself before installing anything.
