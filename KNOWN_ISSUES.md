# Open validation and design risks

- No licensed Unity installation, macOS, Xcode or device here. Package resolution, generated URP resources, instancing stripping setting, legacy input, actual safe areas and pipeline scripts need editor validation.
- No Jobs/ECS acceleration yet. Congestion raises local query cost. Units can stall and groups can pass isolated enemies. Bow visibility samples the launch line at subcell intervals. Arrows in flight do not retarget or recheck cover. March uses fixed ranks without tactical commands. Ordered collision resolution can favor earlier slots. Top-down projection can still obscure units in adjacent ranks. The 10,000-unit mixed simulation exceeded the 40 ms tick budget at P99 on Linux. Towers are passive obstacles with no garrison. No wall-top navigation or localized field repair.
- Static engine model, basic bob and tilt, opaque particles, ground shadow discs and diagnostic IMGUI require art and profiling passes. Limited camera controls. No sound or haptics. Runtime statistics cover a subset of the target counters. No native playback or frame capture has been verified.
- Pin transitive packages after verified Unity resolution. Confirm editor patch, Xcode compatibility, actual runner capacity and signing access before distribution.

## Defender slice

- The HUD uses Unity IMGUI. Readability, touch precision, rendering cost and iOS file replacement require device checks. A radius around the keep represents capture. Troops automatically deploy and intercept. A completely enclosed section may isolate troops until attackers break through. No wall-top orders yet.
- Milestone rewards, permanent unlocks, sound and final art are pending. The forge currently has four damage tiers. Balance is provisional. The checkpoint restarts an interrupted wave and cannot resume a projectile in flight.
- The automatic iPhone API build excludes the Unity editor, shader compiler, native linker and signing. It cannot produce an installable app.

## Web release

Requires WebAssembly and WebGL. Browser storage can be cleared or evicted. Planning checkpoints restart the current assault after reload. Cached web releases can remain active while older tabs are open. Large wave speed and memory on physical iPhones have not been profiled. This release includes Defender on Twin Bridges. Attacker mode and permanent progression remain pending.
