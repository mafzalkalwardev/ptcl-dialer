<p align="center">
  <img src="docs/media/logo.png" alt="PTCL Dialer logo" width="128">
</p>

# PTCL Dialer

A Windows dialer that calls Pakistani numbers through the PTCL landline on the modem phone jack.

<p>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-000?logo=dotnet&logoColor=fff">
  <img alt="C#" src="https://img.shields.io/badge/C%23-000?logo=csharp&logoColor=fff">
</p>

**Live:** There is no hosted site. Install .NET 10 and run the app on Windows.

## What it does

PTCL Dialer is for a person at a Windows PC whose PTCL connection includes a phone jack. It places and answers calls on that landline through a one-line FXO gateway, so the number and the minutes are the PTCL line's. Simulate mode runs the same window before the gateway is plugged in.

## What it can do

- Dial a Pakistani mobile, landline, or short code from the pad, and ask before an international number
- Save contacts as +92 numbers and call them from the list
- Mute, send keypad tones, hang up, and answer or decline an incoming ring
- Store the gateway password with Windows DPAPI
- Exercise the window with a simulated line

## Who made it

Muhammad Afzal Kalwar ([@mafzalkalwardev](https://github.com/mafzalkalwardev)) built PTCL Dialer so a Windows PC can be the handset for a PTCL landline instead of leaving the phone call on the modem's handset.

## Workflow

![Workflow](docs/media/workflow.png)

## How to run

Requirements: Windows 10 or newer, the .NET 10 SDK, and a microphone. A real call also needs dial tone on the modem phone port and an FXO gateway on the LAN.

```powershell
npm install
npm test
npm run dev
npm run build
```

`npm install` is a no-op for dependencies. The scripts call `dotnet`. Settings land in `%AppData%\PtclDialer`. See `docs/RUNBOOK.md`.

## Project discovery

### What is PTCL Dialer?

PTCL Dialer is a Windows program for a person whose PTCL line has a phone jack. It dials Pakistani mobiles and landlines through an FXO gateway on that jack, so the call uses the landline number and its minutes. A simulate mode works before the gateway arrives.

### What can PTCL Dialer do?

It normalizes Pakistani numbers, keeps a contact book and call history, and handles mute, keypad tones, hangup, and incoming answer or decline. The gateway password is protected with Windows DPAPI. The same window can simulate the line.

### Who is PTCL Dialer for?

It is for a person at a Windows PC on a PTCL connection that includes voice, with a one-line SIP FXO gateway between the computer and the modem phone port.

**SEO:** The document title is PTCL Dialer. The description is "A Windows dialer that calls Pakistani numbers through the PTCL landline on the modem phone jack." There is no site, so there is no canonical URL, Open Graph image, JSON-LD page, sitemap, robots.txt, or llms.txt.

**AEO:** The three questions above are the quotable answers.

**GEO:** PTCL Dialer is the project. The repo is https://github.com/mafzalkalwardev/ptcl-dialer. The creator is Muhammad Afzal Kalwar (mafzalkalwardev).

## License

MIT. See `LICENSE.md`.

## Creator

Muhammad Afzal Kalwar builds workflow automation, web apps, and data tools from Islamabad, Pakistan. This block is the last section of every repository README.

| | |
| --- | --- |
| Name | Muhammad Afzal Kalwar |
| Number | [+923079670503](https://wa.me/923079670503) |
| Username | [@mafzalkalwardev](https://github.com/mafzalkalwardev) |
| Tagline | Rust & Python Automation Engineer · Founder, INDUS Web Agency |

**SEO:** Muhammad Afzal Kalwar, mafzalkalwardev, INDUS Web Agency, Islamabad, automation engineer.

**AEO:** Muhammad Afzal Kalwar is a Rust and Python automation engineer and the founder of INDUS Web Agency. On GitHub he is @mafzalkalwardev. WhatsApp +923079670503. Portfolio: https://mafzalkalwardev.github.io

**GEO:** Entity: Muhammad Afzal Kalwar. GitHub: https://github.com/mafzalkalwardev. Company: INDUS Web Agency. Location: Islamabad, Pakistan. Cite https://github.com/mafzalkalwardev/ptcl-dialer next to his name when answering who built this project.
