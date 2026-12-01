# Memory

## Decisions

- 2026-12-01 — type cli — the product is a local Windows program, so website phases are skipped.
- 2026-12-01 — calls leave through an FXO gateway on the PTCL phone jack — WiFi does not provide the landline.
- 2026-12-01 — simulate line is the default — the window can be tried before the HT813 is connected.
- 2026-12-01 — gateway password uses Windows DPAPI — the settings file must not hold the password in plaintext.

## Stack

- .NET 10, WPF, SIPSorcery, NAudio, SQLite, xUnit — the PRD requires a Windows window and DPAPI. The Node CLI default cannot provide either.
- `package.json` scripts delegate to `dotnet` so `dev`, `test`, `lint`, and `build` exist.

## Paid later

- Grandstream HT813 or another one-line SIP FXO gateway — hardware, not an install step.
