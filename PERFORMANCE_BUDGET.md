# Provisional targets

5,000 active troops at 60 Hz on high-end phones and 30 Hz on older supported phones allow 16.67 and 33.33 ms respectively for a rendered frame. The simulation ticks at 25 Hz. 10,000 troops are a stretch workload. Test the full spawn count and log survivors separately.

For device acceptance, sample sustained CPU, GPU, frame intervals, simulation, memory, GC, draws, active units, projectiles and thermal state on named devices. Report mean FPS and reciprocal mean of the slowest 1% frame times. Record battery mode, device OS, build hash, quality tier and test duration. Repeat from cold and after thermal soak. Short Linux runs cannot establish these budgets.
