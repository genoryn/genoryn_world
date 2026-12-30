# Genoryn World 0.4.5 · Meridian

**Windows x64** · [Player guide](https://github.com/genoryn/genoryn_world/blob/main/docs/FIELD-GUIDE.md) · [Gallery](https://github.com/genoryn/genoryn_world/blob/main/docs/GALLERY.md#windows-045)

- Open **Space → Graphics**. The train starts at night. You can also select daybreak or a 24-minute sun cycle. Four presets change texture resolution, reflections, lighting, rain and antialiasing.
- In the assembly hall, recessed fixtures light the seating banks. On the observation deck, the renewed stone reflects the network through moving water. Wet soles leave prints that dry as you walk inside.
- Look for the new step trim, the wood grain on the conference tables and the moving overhead pendants. Acceleration and braking now move the lamps about their ceiling bearings.
- Your view settles as your foot lands. Riders shift their weight and respond to wind. On the terrace, nearby drones react to the passenger's position, local talk state and storms.
- Footsteps come from contact points. The sheltered deck, metal steps, wet terrace and quieter seating areas have different responses. Distant footsteps fade and speech ducks the effects.
- Existing voice rules, character roles, networking and seat assignments are unchanged. This update requires no wallet or blockchain changes.

## Rendering and scope

The Unity Built-in renderer uses HDR intermediate buffers, projected reflections, ambient shading and a screen-space approximation of bounced light and contact shadows. Geometry outside the screen cannot contribute to that bounce. Motion blur follows camera movement. Focus is selective while inspecting. Exposure uses the sky and the distance to the outside. Lighting is art-directed and does not represent measured lux.

The sky changes independently of the room clock. Effects on actors are visual and cannot change movement permissions. The assembly benchmark is an offline graphics test with synthetic riders. It does not estimate room capacity or network latency.

Materials include [Metal Plate 02](https://polyhaven.com/a/metal_plate_02) and [Granite Tile 02](https://polyhaven.com/a/granite_tile_02) from Poly Haven. Third-party gameplay assets still require their respective licenses for source builds.

## Verify the Windows download

Download **GenorynWorld-0.4.5-Setup.exe** from [Releases](https://github.com/genoryn/genoryn_world/releases). Check the exact filename, then run the following in the download folder.

```powershell
Get-FileHash .\GenorynWorld-0.4.5-Setup.exe -Algorithm SHA256
```

Expected SHA-256 from the build workstation

```text
1150e03eaca8a26d2a905c8097904285e9aee9cfa5a2767c64450f115d19e825
```

The installer has no Authenticode publisher signature. Check the digest through a trusted independent channel before the first installation. Subsequent updates use the signed channel and signed file inventory. A valid installation does not grant administrative rights.

The preview supports a limited-size room and a moving window of recent blocks. A slow data source can put the city into **SYNCING**. Website export requires a separate opt-in deployment.
