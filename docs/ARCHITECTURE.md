# Architecture

ptcl-dialer is a Windows desktop program. One call uses the line at a time.

## Runtime

`PtclDialer` is the WPF window. It talks to `CallController` in `PtclDialer.Core`. The controller uses either `SimulatePhoneLine` or `SipPhoneLine`.

`SipPhoneLine` in `PtclDialer.Sip` registers nothing. It listens on UDP 5060 and places a direct INVITE to the FXO gateway. The Request-URI user is the dial string. Audio is G.711 (PCMA, then PCMU) through `SIPSorcery` and `WindowsAudioEndPoint`.

## Request path

The window asks `PkNumber` to turn the typed number into a dial string. `CallController` starts the line. In gateway mode the INVITE goes to `sip:<digits>@<gateway>:5062`. The gateway goes off-hook and DTMF-dials the PTCL jack. RTP stays on the LAN between the PC and the gateway. Hangup sends SIP BYE. An incoming ring is an INVITE from the gateway to `sip:pc@<this-pc>:5060`.

## Data

`DialerDatabase` stores contacts and call history in SQLite at `%AppData%\PtclDialer\dialer.db`. `SettingsStore` writes gateway settings beside it. The SIP password is DPAPI ciphertext.

## Tests

`tests/PtclDialer.Core.Tests` covers number normalization, the contact book, and the simulated call path. Gateway audio is not exercised in CI.
