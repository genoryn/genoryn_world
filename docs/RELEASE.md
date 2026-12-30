# Genoryn World 0.4.3 · Meridian

**Windows x64** · [Player guide](https://github.com/genoryn/genoryn_world/blob/main/docs/FIELD-GUIDE.md) · [Gallery](https://github.com/genoryn/genoryn_world/blob/main/docs/GALLERY.md)

- Take a seat at the new ten-person table on the lower deck. Turn around at boarding, approach an empty chair and press **E**. Hold **F** to talk.
- Passengers have slimmer silhouettes. Their stride follows distance, feet plant during steps and nearby speakers make small conversational movements. Sitting down and standing up follow the shape of the chair.
- Each of the six upstairs rooms has its own fittings. The floor lights stop at the stair opening. The track stays clear of the rear glass on descents.
- The carriage now has 28 overhead speakers. The nearest sources share a clock, fade with distance and dip during speech. Press **M** to mute music locally.
- Close the previous player and reopen the launcher to update before joining the official room. Your existing game account still works.

## Verify the Windows download

Download **GenorynWorld-0.4.3-Setup.exe** from [Releases](https://github.com/genoryn/genoryn_world/releases). Check the exact filename, then run the following in the download folder.

```powershell
Get-FileHash .\GenorynWorld-0.4.3-Setup.exe -Algorithm SHA256
```

Expected SHA-256 from the build workstation

```text
fa6815ab85a2f2addf9551d93217ebd1a7e0436f69003be16df10d4395968487
```

The installer has no Authenticode publisher signature. Check the digest through a trusted independent channel before the first installation. Subsequent updates use the signed channel and signed file inventory. A valid installation does not grant administrative rights.

The preview supports a limited-size room and a moving window of recent blocks. A slow data source can put the city into **SYNCING**. Website export requires a separate opt-in deployment.
