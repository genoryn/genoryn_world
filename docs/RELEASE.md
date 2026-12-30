# Genoryn World 0.4.4 · Meridian

**Windows x64** · [Player guide](https://github.com/genoryn/genoryn_world/blob/main/docs/FIELD-GUIDE.md) · [Gallery](https://github.com/genoryn/genoryn_world/blob/main/docs/GALLERY.md)

- Hold **F** to talk. Quiet voices receive automatic gain and strong peaks are limited. The train quiets during speech.
- Nearby conversation stays at full level through four metres. It fades to silence at twelve. The round table uses this same curve. Meetings stay within the room.
- **Tab → Voice volume** lets you choose 25–150% for this device. Start at 100%. Your preference survives a restart.
- When Zarazi is in the host chair, his voice goes to all decks. A passenger speaking anywhere in the assembly hall can be heard by Zarazi and by nearby listeners. The question stays off the train-wide broadcast. Standing ends this mode. Individual mutes still apply.
- Reopen the launcher to update before joining the official room. Existing accounts are unchanged.

## Verify the Windows download

Download **GenorynWorld-0.4.4-Setup.exe** from [Releases](https://github.com/genoryn/genoryn_world/releases). Check the exact filename, then run the following in the download folder.

```powershell
Get-FileHash .\GenorynWorld-0.4.4-Setup.exe -Algorithm SHA256
```

Expected SHA-256 from the build workstation

```text
c13a4208c2f55a73b2bceb428c31ed3bb20666a7063321c8d744e1327265a005
```

The installer has no Authenticode publisher signature. Check the digest through a trusted independent channel before the first installation. Subsequent updates use the signed channel and signed file inventory. A valid installation does not grant administrative rights.

The preview supports a limited-size room and a moving window of recent blocks. A slow data source can put the city into **SYNCING**. Website export requires a separate opt-in deployment.
