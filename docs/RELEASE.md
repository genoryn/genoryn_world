# Genoryn World 0.4.6 · Meridian after dark

**Windows x64** · [Player guide](https://github.com/genoryn/genoryn_world/blob/main/docs/FIELD-GUIDE.md) · [Gallery](https://github.com/genoryn/genoryn_world/blob/main/docs/GALLERY.md#windows-046)

## Inside the train

- Walk to the front windows to see the compass inlaid on both decks. Visit the server gallery to see the new perforated faces, vent grilles, handles and cabinet indicators. The lights are decorative. Select a block in the model to see miner contributions.
- Visit a meeting suite for a closer look at the stationery and table settings. Walk outside during a stop and follow the covered terrace to the warm reading lamps. Rain runs off the curved eaves into drain grates and ripples across the stone.
- Look past the Genesis ring to see aerials, service galleries and diagonal braces. The six tower profiles still represent the same network activity. The model and distant towers use simpler shared geometry.
- Daylight controls have been retired. An old time-of-day preference is cleared on a normal startup. Other graphics settings remain available. Use Space → Graphics → Rain on glass to change the droplets.
- Chat, proximity audio, seat permissions and the train schedule retain their previous rules.

## Rendering and scope

The Unity Built-in pipeline uses HDR buffers, screen-space bounce and contact shading, projected reflections and an art-directed lunar sky. Drops sample a single extra opaque color copy per camera on High and Ultra. Very thin surfaces and objects outside the image may have incomplete reflections. The build uses rasterization. The [performance report](RENDERING-046.md) records the initial and repeat runs, including slow frames.

Materials include [Metal Plate 02](https://polyhaven.com/a/metal_plate_02) and [Granite Tile 02](https://polyhaven.com/a/granite_tile_02) from Poly Haven. Third-party assets require their respective licenses for source builds.

## Windows release candidate

Only use the installer from the approved release channel when available. The source snapshot may be ahead of the public release. Verify the exact filename and digest before installing.

```powershell
Get-FileHash .\GenorynWorld-0.4.6-Setup.exe -Algorithm SHA256
```

Expected SHA-256 from the build workstation

```text
835723466c13979b97f8760bb1a6b78d4e1c91c0c88bdcbd9664fca0faf2f4c3
```

The installer has no Authenticode publisher signature. Updates use a signed channel and a signed file inventory. The direct Windows preview runs from the bundled archive offline.
