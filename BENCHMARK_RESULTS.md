# Linux headless baseline

[48 measurements](Benchmarks/linux.csv) from a shared Xeon Platinum 8573C environment, .NET SDK 8.0.428 Release. One serial run, 10 warm-up ticks followed by 150 individually timed steps per case. P99 is the 149th sorted sample. Tiered compilation and host scheduling can affect these short measurements. Other runs matched final alive, shot and breach counts. The suite checks closed and opened routes, reload exclusion, flight timing, blast casualties, velocity, combat deaths, noncombat survival, occupancy and counts.

| Mixed spawn | End alive | Mean ms/tick | P99 ms/tick |
|---:|---:|---:|---:|
| 5,000 | 4,814 | 4.9648 | 10.6216 |
| 10,000 | 9,820 | 8.7034 | 15.7772 |

Mixed now runs River Gate. Terrain, spawn distance, shot placement and wall durability changed together, so comparisons with the first sandbox cannot isolate terrain overhead. A separate 220-tick regression checked every position for water and wall collisions with 2,500 soldiers and confirmed use of both crossings.

No managed bytes were counted on the measured thread in those tick windows. Heap samples are process-wide estimates after each case. Gen0 is the process collection delta. Combat reduces active counts over time. No desktop Unity or phone measurements exist. Render FPS, lows, GPU, draws, thermal state, total frame CPU time and native memory remain unmeasured. The offline movie uses a fixed playback rate.
