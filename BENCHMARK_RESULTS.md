# Linux headless baseline

[48 measurements](Benchmarks/linux.csv) from a shared Xeon Platinum 8573C environment, .NET SDK 8.0.428 Release. One serial run, 10 warm-up ticks followed by 150 individually timed steps per case. P99 is the 149th sorted sample. Tiered compilation and host scheduling can affect these short measurements. Other runs matched final alive, shot and breach counts. The suite checks closed and opened routes, reload exclusion, flight timing, blast casualties, velocity, combat deaths, noncombat survival, occupancy and counts.

| Mixed spawn | End alive | Mean ms/tick | P99 ms/tick |
|---:|---:|---:|---:|
| 5,000 | 4,453 | 3.6127 | 8.0436 |
| 10,000 | 9,461 | 7.5680 | 17.2488 |

No managed bytes were counted on the measured thread in those tick windows. Heap samples are process-wide estimates after each case. Gen0 is the process collection delta. Combat reduces active counts over time. No desktop Unity or phone measurements exist. Render FPS, lows, GPU, draws, thermal state, total frame CPU time and native memory remain unmeasured. The offline movie uses a fixed playback rate.
