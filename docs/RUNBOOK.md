# Run

## Requirements

- Windows 10 or newer
- .NET 10 SDK
- A microphone and speakers or a headset
- For a real call: a PTCL modem phone port with dial tone, and a one-line SIP FXO gateway on the same LAN

## Setup

```powershell
dotnet restore
```

Settings are created on first launch under `%AppData%\PtclDialer`.

## Develop

```powershell
dotnet run --project src/PtclDialer
```

Leave **Simulate line** on until the gateway is connected.

## Test

```powershell
dotnet test
```

## Build

```powershell
dotnet build
```

## Deploy

This program runs on the PC. It is not hosted. The release step tags `v0.1.0` on GitHub. No site URL.

## Environment

The app does not read environment variables. There is no `.env.example`.
Gateway host, port, auth, devices, and the simulate switch are in the Settings window.
