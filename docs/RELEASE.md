# Genoryn World 0.4.2 · Meridian

**Windows x64** · [Player guide](https://github.com/genoryn/genoryn_world/blob/main/docs/FIELD-GUIDE.md) · [Gallery](https://github.com/genoryn/genoryn_world/blob/main/docs/GALLERY.md)

- Open **Space** for the schedule. See the local clock, room, deck and invitation status. Open **Tab** for passengers and voice.
- Turn toward either side of the train before reaching the network model. Two full-length mirrors reflect your current character.
- Cable and model calculations now run off the rendering thread. Delayed time samples no longer drag the train backwards.
- The game opens in borderless full screen with the Genoryn mark.
- Operator access is separated from the public launcher. Internet players use a separate game profile. Register once if you previously played the local preview.

## Verify the Windows download

Download **GenorynWorld-0.4.2-Setup.exe** from [Releases](https://github.com/genoryn/genoryn_world/releases). Check the exact filename, then run the following in the download folder.

```powershell
Get-FileHash .\GenorynWorld-0.4.2-Setup.exe -Algorithm SHA256
```

Expected SHA-256 from the build workstation

```text
fd4723d4ecb2816f57d216f99fb08df7e19dd3021301b78a7d3b29569f01ee17
```

The installer has no Authenticode publisher signature. Check the digest through a trusted independent channel before the first installation. Subsequent updates use the signed channel and signed file inventory. A valid installation does not grant administrative rights.

The preview supports a limited-size room and a moving window of recent blocks. A slow data source can put the city into **SYNCING**. Website export requires a separate opt-in deployment.
