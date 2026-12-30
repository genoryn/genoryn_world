# Assembly service · 0.4.7 validation

Local Windows player, 1920 × 1080, Direct3D 11, NVIDIA GeForce RTX 5090. Synthetic voice and test riders only. These measurements do not represent real microphone sensitivity, internet latency or the experience on another PC.

## Audio and movement

The voice calibration used a generated two-frequency PCM signal at 16 kHz, the same 20 ms frame size for normal speech and PA, and a separate limiter stress signal. Unity sampled the walking visitor’s voice source and a remote footfall bus during movement. Raw source peaks exclude hardware volume. The 60 Hz animation take uses a fixed 1.92 m/s reference walk for visual comparison. The input checks exercise the two playable speeds separately.

~~~text
STUDIO contact 0 rms 0.0676 peak 0.970
STUDIO contact 1 rms 0.1118 peak 0.970
STUDIO contact 2 rms 0.0754 peak 0.724
STUDIO contact 3 rms 0.0494 peak 0.530
ASSEMBLY speech normal 0.1585 PA 0.2803 boost 4.95 dB
ASSEMBLY walking voice PCM 0.232949 foot PCM 0.026354 near 0.0877 far 0.0033
Assembly trial • active models 100
ASSEMBLY standing 99 / 99, largest step 0.04507923
walk-test swept envelope 306.3812..380.8186, low 9.240548 m, links 102
walk-test route 2125.079m, altitude 16.86269..90.99826, weather 0.4430721..1.479947, max delta 0.003053308
walk-test voice levels 1 / 1 / 0.3164063 / 0
walk-test completed
Monitor gain check 0.9940975 / 0.3083035 / 0
walk-test swept envelope 306.3812..380.8186, low 9.240548 m, links 102
walk-test route 2125.079m, altitude 16.86269..90.99826, weather 0.4430721..1.479947, max delta 0.003053308
walk-test voice levels 1 / 1 / 0.3164063 / 0
walk-test completed
Monitor gain check 0.9940975 / 0.3083035 / 0
60Hz continuous walk peak wrist delta 0.05409235 max ankle height 0.1951447
Perf frames 1080 median 11.11 p99 11.48 max 18.14 over40 0
~~~

## Full hall performance

The renderer uses a 180 FPS cap for measurement and a 90 FPS cap for normal play. Each pass warms up for 52 frames and measures 300 frames with 100 local models. The most demanding scene remains the assembly aisle.

| Preset | Camera | Mean FPS | Median ms | p99 ms | Worst ms | Frames over 16.67 ms |
|---|---|---:|---:|---:|---:|---:|
| Ultra | Model | 178.3 | 5.57 | 6.60 | 8.40 | 0 |
| Ultra | Assembly | 99.9 | 9.73 | 16.98 | 54.90 | 3 |
| Ultra | Forward | 179.5 | 5.56 | 6.03 | 6.22 | 0 |
| Ultra | Terrace | 179.6 | 5.56 | 5.96 | 6.10 | 0 |
| High | Model | 178.3 | 5.57 | 6.73 | 7.01 | 0 |
| High | Assembly | 114.2 | 8.46 | 14.69 | 15.78 | 0 |
| High | Forward | 179.4 | 5.56 | 6.00 | 6.22 | 0 |
| High | Terrace | 179.7 | 5.56 | 5.88 | 6.05 | 0 |

## Integration checks

Both the working tree and isolated public source passed the account, room, assembly call, voice, dispatch, online, movement rules, crowd, feed, transit and push-to-talk suites. A local TLS fixture verified that only the authenticated host in seat 101 can call the assembly, send a public address and receive the return channel. The server test also covered protected seating zones, a cooldown, forged roles, and movement allowance at the two new speeds. The in-game crowd test exercised 99 simultaneous standing transitions with one seated host.

Checked 59 nonblank captures in the final render run. The player ran locally. No production room was changed.
