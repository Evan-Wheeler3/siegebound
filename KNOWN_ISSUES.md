# Open validation and design risks

- No licensed Unity installation, macOS, Xcode or device here. Package resolution, generated URP resources, instancing stripping setting, legacy input, actual safe areas and pipeline scripts need editor validation.
- No Jobs/ECS acceleration yet. Congestion raises local query cost. Units can stall and groups can pass isolated enemies. Bow visibility samples the launch line at subcell intervals. Arrows in flight do not retarget or recheck cover. March uses fixed ranks without tactical commands. River Gate is flat. Towers are passive obstacles with no garrison. No elevated navigation or localized field repair.
- Static engine model, basic bob and tilt, opaque particles, ground shadow discs and diagnostic IMGUI require art and profiling passes. Limited camera controls. No sound or haptics. Runtime statistics cover a subset of the target counters. No native playback or frame capture has been verified.
- Pin transitive packages after verified Unity resolution. Confirm editor patch, Xcode compatibility, actual runner capacity and signing access before distribution.
