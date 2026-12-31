# Quality checks

[Field guide](FIELD-GUIDE.md) · [Source setup](DEVELOPER.md) · [Network policy](OPERATIONS.md)

## Passenger motion in 0.4.12

Run an offline capture with `GNRWORLD_CAPTURE` pointing to an existing output directory and `GNRWORLD_ACTING=1`. Leave `GNRWORLD_HOST` unset. Use the Windows build with graphics enabled. Set `GNRWORLD_ACTING=2` to save motion frames as well. Clear both variables after testing.

The review boards ten visitors including the taller host. It checks passenger anchors, hips, boots, knees and wrists at 100 ms intervals for one complete circuit, then checks unloading and a second sequence with contact, speech, sitting and standing. Look for `Acting review` with `errors=0` in the player log. The smoke test samples joint positions. Inspect the clothing, handle clearances and seat transitions in the captures as well.

## Gravity Run in 0.4.11

Run `python Tests/attractions.py` to check both boarding aisles, occupied seats, lock timing, server exit positions, hash-rate independence and film control. Run `python Tests/crowd.py` separately for the room limit. The room test uses loopback clients.

For the offline Unity proof, set `GNRWORLD_CAPTURE` to an empty absolute output directory and `GNRWORLD_ORBIT` to `1` in a process with no room host. Run the Windows player directly. Inspect the log for the peak speed and zero failures, then review the station, track, projection, pendant and departure frames. The capture includes all ten boarding positions, followed by a nine-passenger load test from seat ten and an articulated descent. Clear these test variables before interactive play.

The 0.4.11 capture checks all ten boarding cameras and samples the track every 50 ms. Use the Shells view for the new seat profile and Run3950 and Run4228 for the two sides of the cloud boundary. In the loopback check, ten connected clients boarded, an eleventh stayed on the platform, and voice from one rider reached the other nine riders. All ten were released on return.

## Audio and chat in 0.4.8

On Windows, run `pwsh -NoProfile -File Tests/talk.ps1` to check input gain, PCM clipping, slow input startup, cancellation and repeated presses without a microphone. To test the Unity menu with a local room, use a dedicated player.

```powershell
$env:GNR_DEV_AUDIO_CHECK='1'
try { ./Build.ps1 } finally { $env:GNR_DEV_AUDIO_CHECK=$null }
python -B Tests/sound_review.py
```

The review player lives under `work/sound048/bin`. Never distribute it. The fixture binds to loopback, uses a simulated input and silences the output after checking its signal. It checks the meter, replay, test isolation, both Enter keys, a refused message and the host seat. The hidden QA player ignores window focus events. The regular build stops a preview on focus loss.

For a physical test, open **Tab → Audio devices**. Select devices and check the left and right cues with headphones. Speak during the three-second test. A second client should hear silence. Switch away mid-recording to verify cancellation. Reopen the game to check saved devices. Hold **F** in the host chair and have a second rider on a different deck verify the announcement. Repeat after standing up to check normal distance limits. Check both Shift keys while walking straight, diagonally and on the stairs.

## Voice checks in 0.4.4

Run `python -B Tests/voice.py`, `python -B Tests/dispatch.py` and `python -B Tests/room.py` separately. Synthetic speech-band frames exercise the per-speaker envelope, sudden loud peaks, silence, hum and hiss. The room tests cover the 12 m cutoff, nearby questions, the host return feed, mutes, room boundaries and standing up. The server sets both routing flags.

A separate Unity playback test used a quiet copy of the existing boarding announcement as 16 kHz mono frames. The meter sampled both listener channels in an isolated player with the production visitor playback code and no background ambience. These are relative digital levels at 100% listening volume. They do not measure sound pressure at a headset.

| Route | RMS, dBFS |
| --- | ---: |
| Unprocessed, 1 m | −48.34 |
| Balanced, 1 m and 4 m | −24.11 |
| Balanced, 6 m | −25.58 |
| Balanced, 8 m | −30.13 |
| Balanced, 10 m | −40.23 |
| Ordinary voice at 12 m | Silent |
| Question to host at 18 m | −24.11 |
| Host broadcast at 41 m | −24.11 |

## Meridian 0.4.3 regression routes

Run each command separately from the project root. Use a Windows player build, a configured public data source and a free local test port. The two-client checks use temporary accounts. They do not use a microphone.

```powershell
python -B Tests/transit.py
python -B Tests/players.py --salon
python -B Tests/players.py --window
python -B Tests/players.py --ride
```

The salon route follows both clients from boarding to adjacent chairs 172 and 181 and back to standing. The window route splits the clients across the decks and checks their view after standing. The ride route checks assembly access. A server position correction fails the route. Use the chair checks separately from the 100-client loopback load test.

To inspect the geometry offline, set **GNRWORLD_CAPTURE** to a new empty output directory and **GNRWORLD_SALON** to **1** before launching the standalone player. Set **GNRWORLD_MOTION** to **1** to record 600 motion frames at a simulated 60 Hz. Unset these variables after the review. The images include staged characters, all six meeting spaces, both stair angles and a rear view at the descent. The log reports wrist displacement, ankle height and audio levels. These are diagnostic samples, not a listening test on a physical headset.

## Measuring the recurring stall

The original player rebuilt the cable loom and its tabletop copy on the rendering thread. The 0.4.2 player moves the geometry calculations to a worker, reuses tower meshes and retains only the newest waiting snapshot. The main thread commits completed geometry. A separate clock correction limits small speed adjustments and ignores delayed backward samples.

| 12-second local replay | Original renderer | Updated renderer |
| --- | ---: | ---: |
| Frames observed | 1,068 | 1,080 |
| Median frame interval | 11.11 ms | 11.11 ms |
| 99th percentile interval | 11.53 ms | 11.59 ms |
| Longest interval | 34.16 ms | 17.95 ms |

Both tests used one Windows workstation, a 90 fps cap, a 1600 × 900 window and six updates from the same archive. Timings are wall-clock samples from [RideBench](../Game/Assets/Scripts/RideBench.cs). The difference was concentrated in the worst frame. The 99th percentile did not improve. The exercise excludes startup. It does not predict performance on every GPU or establish a latency guarantee for the Internet service.

To replay the timing test on a built development player, use PowerShell from the project root.

```powershell
$env:GNRWORLD_PERF = "1"
try {
    Start-Process -FilePath ".\Build\0.4.12\GenorynWorld.exe" -ArgumentList "-screen-fullscreen 0 -screen-width 1600 -screen-height 900" -Wait
} finally {
    Remove-Item Env:GNRWORLD_PERF
}
```

Read the lines beginning with **Perf** in the Unity player log. This test is restricted to an offline player. A separate visual fixture uses simulated characters and example events for the menu and mirror comparisons.

## Local regression suites

Use a temporary environment with Python, the gateway dependencies, cryptography, aiohttp and certifi. The following commands use isolated local fixtures.

```powershell
python Tests/accounts.py
python Tests/online.py
python Tests/dispatch.py
python Tests/carriage_rules.py
python Tests/transit.py
python Tests/crowd.py
python Tests/feed_test.py
```

| Check | Evidence to collect |
| --- | --- |
| Authentication | Missing device certificate, wrong IP, replay, wrong server certificate and unknown build are rejected |
| Identity lifetime | Deleting an account before boarding prevents its pending connection from inheriting a replacement account |
| Transport | Two passengers exchange chat and synthetic silence with TLS 1.3 |
| Movement | Blocked areas, stair transitions, terrace closure, sitting and standing |
| Crowd | 100 loopback passengers occupy unique seats. This does not measure 100 rendered clients or public capacity. |
| Feed | Site certificate, address allowlist, stale documents, response limits, unexpected fields and duplicate events |
| Mirrors | Inspect front and oblique views on each side, gesture, look away and check that no body clips into the main camera |
| Calendar | Check empty state, a fourth event, long titles and several audience types |

A synthetic voice packet checks delivery. Use two consenting participants and headphones to assess actual microphone quality. Never include live credentials, enrollment material or private messages in a public report.

## Reproducing the graphics tests

Run from the repository root in a separate PowerShell session after building the Windows player. Use a test PC with a graphics device. The stress camera explicitly renders into a target even if the desktop is minimized. A normal interactive player window is required for the menu captures.

```powershell
$env:GNRWORLD_HOST = $null
$env:GNRWORLD_PERF = '3'
$env:GNRWORLD_FULLHALL = '1'
$env:GNRWORLD_TIER = '3'
$log = Join-Path $PWD 'work/graphics.log'
Start-Process -FilePath '.\Build\0.4.12\GenorynWorld.exe' -ArgumentList @('-force-d3d11','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080','-logFile',$log) -WindowStyle Hidden -Wait
Select-String -Path $log -Pattern 'STUDIO route|FAIL|Exception|Rendering stopped'
```

Set the tier to 0 for Low, 1 for Medium, 2 for High and 3 for Ultra. A run contains four camera passes with 52 warm-up frames and 300 measured frames each. The log reports mean FPS, frame times in milliseconds and the count over 16.67 ms. Normal play caps the frame rate at 90. The benchmark caps it at 180. It moves the camera through synthetic riders. This test does not connect to a room.

For the material checks, unset GNRWORLD_PERF and set GNRWORLD_CAPTURE to an empty output directory and GNRWORLD_STUDIO to 1. The player captures the four presets and three window rain levels under the permanent night sky, checks contact sound buffers, then exercises the asynchronous map transition path. Clear these environment variables before launching a normal game.

The distance meshes ship in Resources. To regenerate them after changing the original garments, install NumPy, SciPy and fast-simplification 0.2.0 in an isolated environment and run `python Tools/DistanceMeshes.py` from the repository root. This optional offline step preserves material boundaries.


## Assembly call

Run `python -B Tests/assembly_call.py` and `python -B Tests/online.py` from the source root. For the Unity audio check set GNRWORLD_SOUNDTEST=1 as well as GNRWORLD_STUDIO=1 with an empty GNRWORLD_CAPTURE directory and no room host. Search the player log for ASSEMBLY and FAIL. The test uses synthetic audio and samples the source buses. Run a separate capture with GNRWORLD_LOAD=1 and no studio flag for the crowd transition.
