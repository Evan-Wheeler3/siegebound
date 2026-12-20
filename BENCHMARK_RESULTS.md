# Linux headless baseline

[48 measurements](Benchmarks/linux.csv) from a shared Xeon Platinum 8573C environment, .NET SDK 8.0.428 Release. One serial run, 10 warm-up ticks followed by 150 individually timed steps per case. P99 is the 149th sorted sample. Tiered compilation and host scheduling can affect these short measurements. Other runs matched final alive, shot and breach counts. The suite checks closed and opened routes, reload exclusion, flight timing, blast casualties, velocity, combat deaths, noncombat survival, occupancy and counts.

| Mixed spawn | End alive | Mean ms/tick | P99 ms/tick |
|---:|---:|---:|---:|
| 5,000 | 4,851 | 7.6776 | 28.3500 |
| 10,000 | 9,854 | 13.4883 | 59.5609 |

Mixed runs Twin Bridges. [Repeat timings](Benchmarks/linux-repeat.csv) varied with host load, including video encoding during the latter part of the repeat. At 10,000 the mean was 23.92 ms on repeat and both runs exceeded the 40 ms tick budget at P99. Terrain and contact resolution changed together. A separate 220-tick regression checked every position for water and wall collisions with 2,500 soldiers and confirmed use of both crossings.

No managed bytes were counted on the measured thread in those tick windows. Heap samples are process-wide estimates after each case. Gen0 is the process collection delta. Combat reduces active counts over time. No desktop Unity or phone measurements exist. Render FPS, lows, GPU, draws, thermal state, total frame CPU time and native memory remain unmeasured. The offline movie uses a fixed playback rate.

## Replay diagnostics

Across 300 ticks of the 2,500-unit trace, 491,024 of 697,290 live soldier samples in commit f83b3b5 had a nearest neighbor closer than 0.8 world units. The revised trace had zero of 710,295 and a minimum distance of 0.91993. Successive displacement pairs with a dot product below −0.0004 decreased from 323,622 to 152. The latter proxy includes deliberate direction changes. Neither measure tests Unity frame pacing. The changed map and casualties prevent attributing all differences to one fix.
