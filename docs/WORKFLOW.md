# Workflow

```mermaid
flowchart LR
  user[Caller]
  window[PtclDialer]
  plan[PkNumber]
  line[PhoneLine]
  gw[FxoGateway]
  ont[PtclPhoneJack]
  user --> window
  window --> plan
  plan --> line
  line -->|"SIP and RTP"| gw
  gw -->|RJ11| ont
```
