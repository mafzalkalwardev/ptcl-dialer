# Security policy

## Reporting

Use GitHub private vulnerability reporting on this repository.
Do not open a public issue for a security report.
Do not include exploit details, credentials, or live customer data.

## Supported versions

| Version | Supported |
| --- | --- |
| 0.1.x | yes |

## Secrets

The app does not read environment variables. There is no `.env` file.
The gateway password is protected with Windows DPAPI in `%AppData%\PtclDialer\settings.json`.
Contacts and call history stay in `%AppData%\PtclDialer\dialer.db`.
Do not commit those files. Do not forward SIP ports 5060 or 5062 from the router.
