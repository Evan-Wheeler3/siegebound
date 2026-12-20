# SIEGEBOUND

[Watch River Gate](https://evan-wheeler3.github.io/siegebound/) · [All 48 benchmark results](Benchmarks/linux.csv)
Native landscape iPhone siege strategy game in development. The first slice is a battlefield laboratory. See [status](PROJECT_STATUS.md), [build instructions](BUILD_GUIDE.md) and [measurements](BENCHMARK_RESULTS.md).

Run the portable regression and benchmark suite with .NET 8.

    dotnet build Tools -c Release
    dotnet Tools/bin/Release/net8.0/Bench.dll > results.csv

For Unity, open the root project in the pinned editor, run **Siegebound → Generate Battlefield** in a clean editor session and enter Play. The generator replaces the current scene. The first editor import and playback remain unverified.

Mixed opens River Gate. Aim near the left gate tower to open a route to the timber bridge. The narrower right bridge offers a second route. Slopes increase travel time and water is impassable. Choose a troop count to restart, cycle workloads with the upper mode button, drag to pan and pinch or twist to zoom or rotate. Use **Aim catapult**, touch the ground to position the gold circle and tap **Fire** when ready. Aim suspends automatic firing. Pause permits targeting. Simulation advances on resume.
