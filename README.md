# SIEGEBOUND

[Web app entry point](docs/index.html) · [All 48 benchmark results](Benchmarks/linux.csv)

A touch-first 3D siege game for the browser. The web app runs the Defender C# simulation through WebAssembly and renders with Three.js. The native Unity project remains available separately. The earlier [sandbox replay](docs/replay.html) is archived. See [status](PROJECT_STATUS.md), [build instructions](BUILD_GUIDE.md) and [measurements](BENCHMARK_RESULTS.md).

## Defender on iPhone

Open the play link in Safari and turn the phone sideways. To install the web app, choose Share → Add to Home Screen. Load once online for offline caching. Save storage depends on the browser profile and may be separate in the Home Screen app. The menu has Undo, sound and restart. Tap ? for the controls.

Begin with 1,500 gold, 20 guards, six archers and a keep. Drag **Wall** horizontally or vertically across empty ground. The outline previews the cost. Release to purchase, or drag into the toolbar to cancel. Tap **Tower** and then its position. **Refill** fills every vacant infantry slot for 50 gold, with a 15-second simulation cooldown during assaults. **Barracks** adds 10 empty slots for 200 gold this run. **+ Bow** adds one archer for 35 gold. Barracks and forge upgrades have no fixed maximum. Waves keep growing, with attackers arriving in groups of up to 5,000. When you begin a wave, guards and archers deploy automatically near the keep and advance toward the fight. Casualties are permanent and survivors keep their remaining health. **Repair** restores one damaged or collapsed section. **Forge** improves attacks for the run.

Tap **Begin wave** to fight. The enemy can choose an opening or break masonry. Protect the gold flag. Use **Aim catapult** to place the blast ring and **Fire** to launch. A stone takes 1.2 seconds to land and can damage your own walls and troops. Pan with one finger in Pan mode and pinch or rotate with two. Use **Center** to return to the keep.

Planning purchases and cleared waves save locally. Backgrounding during combat pauses the game. A cold restart during an assault returns to the pre-wave checkpoint. Losing the keep ends the run. The best completed wave is retained separately.

## Validation

Run the portable regression and benchmark suite with .NET 8.

    dotnet build Tools -c Release
    dotnet Tools/bin/Release/net8.0/Bench.dll > results.csv

For Unity, open the root project in the pinned editor, run **Siegebound → Generate Battlefield** in a clean editor session and enter Play. The generator replaces the current scene. The first editor import and playback remain unverified. Select **Lab** and confirm to enter benchmarks.

Mixed opens River Gate. Aim near the left gate tower to open a route to the timber bridge. The narrower right bridge offers a second route. Slopes increase travel time and water is impassable. Choose a troop count to restart, cycle workloads with the upper mode button, drag to pan and pinch or twist to zoom or rotate. Use **Aim catapult**, touch the ground to position the gold circle and tap **Fire** when ready. Aim suspends automatic firing. Pause permits targeting. Simulation advances on resume.
