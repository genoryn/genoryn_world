# Genoryn World 0.4.6 · Windows test report

Unity 6000.7.1f1 on Windows 11, Direct3D 11, GeForce RTX 5090, 1920 × 1080. Each camera pass excludes 52 initialization frames, then measures 300 frames. The player renders the scene to a full-resolution target with the normal shading and post-processing path. The camera moves through a synthetic audience. The normal game caps at 90 FPS. The render benchmark uses a 180 FPS ceiling.

| Cast | Preset | View | Mean FPS | Median ms | p99 ms | Worst ms | Frames over 16.67 ms |
|---:|---|---|---:|---:|---:|---:|---:|
| 100 | Ultra | Network model | 172.3 | 5.58 | 7.84 | 8.19 | 0 / 300 |
| 100 | Ultra | Assembly aisle | 111.7 | 8.55 | 15.53 | 61.05 | 1 / 300 |
| 100 | Ultra | Forward windows | 159.5 | 5.61 | 11.39 | 15.99 | 0 / 300 |
| 100 | Ultra | Terrace | 178.0 | 5.56 | 6.84 | 7.96 | 0 / 300 |
| 100 | High | Network model | 168.3 | 5.68 | 7.74 | 8.98 | 0 / 300 |
| 100 | High | Assembly aisle | 132.0 | 7.36 | 14.00 | 15.09 | 0 / 300 |
| 100 | High | Forward windows | 178.5 | 5.56 | 6.63 | 7.08 | 0 / 300 |
| 100 | High | Terrace | 178.7 | 5.56 | 6.40 | 7.01 | 0 / 300 |
| 100 | Medium | Network model | 169.0 | 5.59 | 10.10 | 11.35 | 0 / 300 |
| 100 | Medium | Assembly aisle | 105.6 | 7.57 | 53.78 | 61.28 | 21 / 300 |
| 100 | Medium | Forward windows | 150.7 | 6.27 | 11.00 | 17.31 | 1 / 300 |
| 100 | Medium | Terrace | 169.9 | 5.61 | 8.92 | 9.96 | 0 / 300 |
| 100 | Low | Network model | 144.6 | 6.60 | 11.20 | 12.54 | 0 / 300 |
| 100 | Low | Assembly aisle | 171.7 | 5.62 | 7.80 | 9.45 | 0 / 300 |
| 100 | Low | Forward windows | 179.4 | 5.56 | 6.03 | 6.43 | 0 / 300 |
| 100 | Low | Terrace | 179.1 | 5.56 | 6.47 | 6.65 | 0 / 300 |
| 65 | Ultra | Network model | 179.6 | 5.56 | 5.77 | 6.17 | 0 / 300 |
| 65 | Ultra | Assembly aisle | 141.5 | 6.80 | 13.48 | 24.85 | 1 / 300 |
| 65 | Ultra | Forward windows | 179.6 | 5.56 | 5.87 | 6.23 | 0 / 300 |
| 65 | Ultra | Terrace | 179.8 | 5.56 | 5.87 | 6.33 | 0 / 300 |
| 100 | Ultra (repeat) | Network model | 177.7 | 5.56 | 7.05 | 7.97 | 0 / 300 |
| 100 | Ultra (repeat) | Assembly aisle | 125.2 | 7.84 | 12.88 | 13.39 | 0 / 300 |
| 100 | Ultra (repeat) | Forward windows | 179.3 | 5.56 | 5.99 | 6.20 | 0 / 300 |
| 100 | Ultra (repeat) | Terrace | 179.6 | 5.56 | 5.91 | 5.98 | 0 / 300 |
| 100 | Medium (repeat) | Network model | 178.5 | 5.56 | 6.52 | 7.88 | 0 / 300 |
| 100 | Medium (repeat) | Assembly aisle | 175.4 | 5.60 | 6.81 | 7.05 | 0 / 300 |
| 100 | Medium (repeat) | Forward windows | 179.3 | 5.56 | 6.16 | 6.53 | 0 / 300 |
| 100 | Medium (repeat) | Terrace | 177.4 | 5.56 | 9.92 | 15.19 | 0 / 300 |
| 100 | High (repeat) | Network model | 174.5 | 5.56 | 7.29 | 43.04 | 1 / 300 |
| 100 | High (repeat) | Assembly aisle | 139.4 | 7.11 | 12.32 | 13.52 | 0 / 300 |
| 100 | High (repeat) | Forward windows | 179.4 | 5.56 | 6.04 | 6.38 | 0 / 300 |
| 100 | High (repeat) | Terrace | 179.5 | 5.56 | 6.03 | 6.19 | 0 / 300 |

## Night service checks

- Decoded 112 player captures and checked them for blank frames. The menu and mirror pass ran in the visible Windows player.
- The hall test activated 100 local models. This is a rendering and animation test. No real user accounts or public game sessions were used.
- The route and collision checks covered the stairwell, the observation decks, seats, doors and the train envelope on descent.
- The four sound banks produced distinct samples below full scale. The radio ducking test measured level changes. The voice and push-to-talk tests used synthetic audio.
- Four quality transitions loaded the correct 2048 or 4096 textures. Timings for the transitions refer to frames across which loading was spread.
- The archive update check queued six snapshots with the camera moving. Its timing is separate from the offscreen graphics benchmark.
- Local regression suites passed for accounts, carriage rules, crowd, dispatch, feed, online gateway fixtures, room, transit and voice. Push-to-talk passed the slow synthetic device test.

### Selected player log lines

```text
walk-test swept envelope 306.3812..380.8186, low 9.240548 m, links 102
walk-test route 2125.079m, altitude 16.86269..90.99826, weather 0.4430721..1.479947, max delta 0.003053308
walk-test voice levels 1 / 1 / 0.3164063 / 0
walk-test completed
Cabin monitor PCM peak 0.005137363 normal 0.01397103 ducked 0.002302201
Monitor gain check 0.9940975 / 0.3083035 / 0
Rider max frame wrist displacement 0.05466542 / ankle height 0.1950185
STUDIO contact 0 rms 0.0676 peak 0.970
STUDIO contact 1 rms 0.1118 peak 0.970
STUDIO contact 2 rms 0.0754 peak 0.724
STUDIO contact 3 rms 0.0494 peak 0.530
STUDIO async 0 res 2048 frames 11
STUDIO async 2 res 4096 frames 17
STUDIO async 1 res 2048 frames 11
STUDIO async 3 res 4096 frames 17
Perf apply 1 ms 0.50
Perf apply 2 ms 1.44
Perf apply 3 ms 0.46
Perf apply 4 ms 1.06
Perf apply 5 ms 0.45
Perf apply 6 ms 0.45
```

## Scope

The render estimates are specific to this GPU, resolution and scene. The four camera passes do not measure live network latency, server capacity, other drivers or 4K display performance. Some single frames exceeded 16.67 ms. The project uses screen-space lighting and projected reflections. It does not enable hardware ray tracing. No production credentials or voice recordings were used for the offline graphics tests.
