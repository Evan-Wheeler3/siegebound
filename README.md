# SIEGEBOUND

[Watch River Gate](https://evan-wheeler3.github.io/siegebound/) · [All 48 benchmark results](Benchmarks/linux.csv)
Native landscape iPhone siege strategy game in development. The native Unity scene starts in Defender. The Lab retains the battlefield benchmarks. The public replay shows an earlier stress fixture. No web player is built. See [status](PROJECT_STATUS.md), [build instructions](BUILD_GUIDE.md) and [measurements](BENCHMARK_RESULTS.md).

## Defender on iPhone

Begin with 1,500 gold, six guards, six archers and a keep. Drag **Wall** horizontally or vertically across empty ground. The outline previews the cost. Release to purchase, or drag into the toolbar to cancel. Tap **Tower**, **Guard** or **Bow** and then a position to buy. Use **Move** to select a blue soldier and tap a second location. **Repair** restores one damaged or collapsed section. **Forge** improves attacks for the run.

Tap **Begin wave** to fight. The enemy can choose an opening or break masonry. Protect the gold flag. Use **Aim catapult** to place the blast ring and **Fire** to launch. A stone takes 1.2 seconds to land and can damage your own walls and troops. Pan with one finger in Pan mode and pinch or rotate with two. Use **Center** to return to the keep.

Planning purchases and cleared waves save locally. Backgrounding during combat pauses the game. A cold restart during an assault returns to the pre-wave checkpoint. Losing the keep ends the run. The best completed wave is retained separately.

## Validation

Run the portable regression and benchmark suite with .NET 8.

    dotnet build Tools -c Release
    dotnet Tools/bin/Release/net8.0/Bench.dll > results.csv

For Unity, open the root project in the pinned editor, run **Siegebound → Generate Battlefield** in a clean editor session and enter Play. The generator replaces the current scene. The first editor import and playback remain unverified. Select **Lab** and confirm to enter benchmarks.

Mixed opens River Gate. Aim near the left gate tower to open a route to the timber bridge. The narrower right bridge offers a second route. Slopes increase travel time and water is impassable. Choose a troop count to restart, cycle workloads with the upper mode button, drag to pan and pinch or twist to zoom or rotate. Use **Aim catapult**, touch the ground to position the gold circle and tap **Fire** when ready. Aim suspends automatic firing. Pause permits targeting. Simulation advances on resume.
