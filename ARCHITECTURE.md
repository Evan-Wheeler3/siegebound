# Battlefield architecture

Battle owns a contiguous array of soldier structs with stable slot IDs. Alternating slots belong to opposing teams. Ranks use shared goals across the map. Each 40 ms step resolves due shots, snapshots positions into a linked cell index, gathers local steering and attack intents and commits accumulated damage. Both armies can strike on the same step. Bow searches use staggered frames. A lethal hit retains velocity for a ballistic death pose.

Two 96 × 96 weighted distance maps serve opposite deployment lines. Solid cells are excluded. Only topology changes trigger a full reflood. A preallocated ring queue relaxes reverse travel costs until stable. Grass and timber cost 10, roads 8, muddy banks 17 and fords 21. Water is excluded. Speed is inversely proportional to cost. Axis-separated movement slides along obstacles. The field is deliberately small. Regional repair and elevated paths are pending. A single pool holds 8,192 projectiles. One burning area lasts three seconds, shorter than the reload. Frame catch-up is limited to four ticks, so overloaded runs slow down.

The CPU reference uses System.Numerics and a single thread for reproducible testing outside Unity. Entities and Burst are pinned but inactive. Preserve this baseline while moving read-only queries to Burst jobs with separate intent buffers and a deterministic reduction. Check slot-level outcomes before replacing it. No cross-platform determinism claim.

Sandbox builds low-poly vertex-colored meshes and submits up to 500 matrices per instanced batch. One component drives the full field. Pooled matrix buffers serve fire, debris, smoke and shadows. Shader lighting is stylized and static. No per-soldier GameObjects. Test variant retention and actual draw calls on Metal.
