# Genoryn World 0.4.5 · Windows test report

Unity 6000.7.1f1 on Windows 11, Direct3D 11, GeForce RTX 5090, 1920 × 1080. Each camera pass excludes 52 initialization frames, then measures 300 frames. The player renders the scene to a full-resolution target with the normal shading and post-processing path. The camera moves through a synthetic audience. The normal game caps at 90 FPS. The render benchmark uses a 180 FPS ceiling.

| Cast | Preset | View | Mean FPS | Median ms | p99 ms | Worst ms | Frames over 16.67 ms |
|---:|---|---|---:|---:|---:|---:|---:|
| 100 | Ultra | Network model | 179.4 | 5.56 | 6.29 | 7.10 | 0 / 300 |
| 100 | Ultra | Assembly aisle | 148.0 | 6.58 | 12.00 | 22.62 | 1 / 300 |
| 100 | Ultra | Forward windows | 179.5 | 5.56 | 6.02 | 6.33 | 0 / 300 |
| 100 | Ultra | Terrace | 179.5 | 5.56 | 6.02 | 6.12 | 0 / 300 |
| 100 | High | Network model | 178.8 | 5.56 | 6.73 | 7.05 | 0 / 300 |
| 100 | High | Assembly aisle | 170.8 | 5.60 | 10.17 | 11.35 | 0 / 300 |
| 100 | High | Forward windows | 179.4 | 5.56 | 6.30 | 6.55 | 0 / 300 |
| 100 | High | Terrace | 179.6 | 5.56 | 5.87 | 6.05 | 0 / 300 |
| 100 | Medium | Network model | 178.8 | 5.56 | 6.49 | 7.02 | 0 / 300 |
| 100 | Medium | Assembly aisle | 178.8 | 5.56 | 6.59 | 7.83 | 0 / 300 |
| 100 | Medium | Forward windows | 179.5 | 5.56 | 5.82 | 6.33 | 0 / 300 |
| 100 | Medium | Terrace | 179.8 | 5.56 | 5.73 | 5.80 | 0 / 300 |
| 100 | Low | Network model | 179.3 | 5.56 | 6.12 | 7.46 | 0 / 300 |
| 100 | Low | Assembly aisle | 179.3 | 5.56 | 5.97 | 6.68 | 0 / 300 |
| 100 | Low | Forward windows | 179.7 | 5.56 | 5.94 | 6.04 | 0 / 300 |
| 100 | Low | Terrace | 179.8 | 5.56 | 5.73 | 5.90 | 0 / 300 |
| 65 | Ultra | Network model | 179.6 | 5.56 | 5.93 | 6.60 | 0 / 300 |
| 65 | Ultra | Assembly aisle | 171.1 | 5.59 | 9.55 | 10.77 | 0 / 300 |
| 65 | Ultra | Forward windows | 179.5 | 5.56 | 5.91 | 5.96 | 0 / 300 |
| 65 | Ultra | Terrace | 179.8 | 5.56 | 5.71 | 5.91 | 0 / 300 |

## Checks

- Decoded 103 player captures and checked them for blank frames. The menu and mirror pass ran in the visible Windows player.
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
Cabin monitor PCM peak 0.00828166 normal 0.01397075 ducked 0.002302165
Monitor gain check 0.9940975 / 0.3083035 / 0
Rider max frame wrist displacement 0.05466709 / ankle height 0.1950189
STUDIO contact 0 rms 0.0676 peak 0.970
STUDIO contact 1 rms 0.1118 peak 0.970
STUDIO contact 2 rms 0.0754 peak 0.724
STUDIO contact 3 rms 0.0494 peak 0.530
STUDIO async 0 res 2048 frames 11
STUDIO async 2 res 4096 frames 17
STUDIO async 1 res 2048 frames 11
STUDIO async 3 res 4096 frames 17
Perf apply 1 ms 0.51
Perf apply 2 ms 0.44
Perf apply 3 ms 0.48
Perf apply 4 ms 0.47
Perf apply 5 ms 0.91
Perf apply 6 ms 0.49
```

## Scope

The render estimates are specific to this GPU, resolution and scene. The four camera passes do not measure live network latency, server capacity, other drivers or 4K display performance. Some single frames exceeded 16.67 ms. The project uses screen-space lighting and projected reflections. It does not enable hardware ray tracing. No production credentials or voice recordings were used for the offline graphics tests.
