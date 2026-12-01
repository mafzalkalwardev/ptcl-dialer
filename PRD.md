# PRD — ptcl-dialer

## Problem

A person on a PTCL connection wants to call Pakistani mobiles and landlines from the PC, using the landline minutes on the modem's phone jack. WiFi only carries data. The PC cannot seize that jack by itself.

## Users

- A person at a Windows PC on a PTCL broadband line that includes voice.
- They have, or will add, a one-line SIP FXO gateway (Grandstream HT813 or equivalent) between the PC and the modem's phone port.

## Stories

- As a caller, I want to dial a Pakistani mobile or landline from a pad, so that the call goes out on my PTCL number.
- As a caller, I want my contacts stored as +92 numbers and dialed with a leading 0, so that I do not misdial the trunk prefix.
- As a caller, I want short codes such as 1122 left unchanged, so that emergency and service numbers still connect.
- As a caller, I want an international 00 number to ask before it dials, so that I do not spend minutes by accident.
- As a caller, I want to mute, send keypad tones, and hang up during a call, so that I can handle a normal phone conversation.
- As a caller, I want an incoming landline ring to show Answer and Decline, so that the PC can be the handset.
- As a caller, I want a simulate mode, so that I can try the window before the gateway arrives.
- As a caller, I want the gateway password protected on this Windows user, so that it is not stored in plaintext.

## Non-goals

- SMS, a second line, or conference calls.
- Reading SIP credentials out of the PTCL modem.
- A public website or a hosted calling service.
- Billing or replacing PTCL's own minute plan.

## Success

A Windows app places and answers one call at a time on the PTCL line through the FXO gateway, keeps a contact book and call history, and can be exercised with the line simulated.

## Constraints

Free tools only unless a paid tool is listed under Paid later. The HT813 is hardware the user buys. It is not installed by this repo.

## Acceptance criteria

- [ ] Pakistani numbers normalize: +92 and leading 0 dial with a trunk 0, short codes stay short, 00 asks for confirmation.
- [ ] Contacts and call history persist in a local database.
- [ ] A simulated call can dial, mute, send a tone, hang up, answer, decline, and record a missed call.
- [ ] The SIP line sends a one-stage INVITE to the gateway, uses G.711, and can mute, send DTMF, and hang up.
- [ ] Settings store the gateway password with Windows DPAPI.
- [ ] The window starts and exposes the dial pad, contacts, in-call controls, incoming answer, and simulate switch.
- [ ] Tests pass with `dotnet test`.
- [ ] No gateway password or contact database is committed.
