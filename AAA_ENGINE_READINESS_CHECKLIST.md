# AAA Game Engine Readiness Checklist

**Review date:** 2026-12-03
**Scope:** Repository source, project layout, and documentation review. This is a practical readiness roadmap, not a certification or a claim that one checklist defines every AAA production.

## How to read the checkboxes

- `[x]` = A baseline implementation is present in the repository. It does **not** mean the feature is production-proven or AAA-complete.
- `[ ] PARTIAL` = Some code or a prototype exists, but important capability, integration, or validation is missing.
- `[ ] REMAINING` = No production-ready implementation was found in the reviewed project, or available evidence is insufficient to count it as done.

A checked baseline feature must still satisfy the quality, performance, platform, and testing criteria below before it should be called AAA-ready. Optional platform targets should be explicitly selected as product goals rather than treated as universal requirements.

## 1. Runtime and engine foundations

- [x] **BASELINE** Game loop, time/delta-time utilities, and a MonoGame host (`GameBase`).
- [x] **BASELINE** GameObject/component model, transforms, and scene lifecycle/management.
- [x] **BASELINE** Keyboard, mouse, and gamepad input APIs.
- [x] **BASELINE** Window/screen configuration and basic camera/view/projection support.
- [x] **BASELINE** Component initialization rollback/cleanup, exactly-once component destruction, idempotent GameObject destruction, single-scene ownership, and mutation-safe update/draw.
- [x] **BASELINE** Scene registration rejects ambiguous names/instances; same-scene loads are no-ops; failed `OnExit`/`OnEnter` callbacks restore the prior scene and transitions can be retried. Temporary runtime smoke checks passed on 2026-12-02.
- [x] **BASELINE** Stable GameObject/component/scene ownership, teardown, rollback, and error aggregation contracts have persistent Runtime tests.
- [x] **BASELINE** Fixed worker pool, priority queues, cancellation, task propagation, and main-thread dispatch are integrated with GameBase and tested.
- [x] **BASELINE** EntityWorld provides generation-safe IDs, generic component storage, stable queries, removal, and disposal with tests.
- [x] **BASELINE** Scene/prefab JSON serialization, hierarchy, transforms, core component round trips, and reusable prefab instantiation are implemented and tested.
- [x] **BASELINE** Primary/additive activation, async streaming/cancellation/unload hooks, and persistent tests exist.
- [x] **BASELINE** EngineConfiguration, structured logger sinks/history, crash capture hooks, and JSON diagnostics export are implemented and tested.
- [x] **BASELINE** EngineApiVersion/EngineApiRegistry provides semantic API compatibility and deprecation tracking with tests.

## 2. Rendering and visual quality

- [x] **BASELINE** Basic mesh/primitive rendering, camera matrices, and MonoGame effect integration; camera projection validates clip/FOV settings and refreshes for the live viewport aspect ratio.
- [x] **BASELINE** Material data model, material presets, and custom-effect/shader hooks.
- [ ] **PARTIAL** Player includes a compiled DesktopGL forward metallic/roughness shader with GGX direct lighting, base/derivative-based normal/specular/emissive maps, and sRGB transfer; the ResourceManager exposes it. It supports up to three directional and four each point/spot lights. Calibrated reference-scene validation, HDR, and renderer-wide color-management controls remain.
- [ ] **PARTIAL** Scene ambient/directional lights feed BasicEffect; the built-in PBR effect additionally consumes bounded point/spot lights and one camera-centered 1024x1024 directional shadow map from a light marked `CastShadows`. Shadow filtering, cascades, stable fitting, configurable quality/bias, and BasicEffect receiving remain.
- [ ] **PARTIAL** RenderGraph resource/pass declarations, dependency ordering, validation, cycle detection, execution, and draw-call counters exist; GPU allocation and forward/deferred tiers remain.
- [ ] **PARTIAL** MonoGame GraphicsDeviceManager exposes a preferred multisampling option; the built-in PBR effect has ACES-style tone mapping and shader exposure, but floating-point HDR targets, color grading, temporal/post-process anti-aliasing, and display/color-management validation remain.
- [ ] **REMAINING** Global illumination, reflection probes, ambient occlusion, decals, volumetrics, and other advanced lighting effects as product requirements.
- [ ] **PARTIAL** Conservative CPU frustum culling is applied to mesh and primitive renderers, with per-renderer visible/culled counters. Opaque renderers draw before transparent renderers; transparent draws sort back-to-front and use alpha blending/depth-read while restoring caller state. Two-sided materials disable face culling. Occlusion culling, GPU instancing, batching, LOD selection, and engine-wide draw-call budgets remain.
- [ ] **PARTIAL** Static model bone hierarchy transforms are applied to mesh rendering; animated GPU skinning and a tested import-to-render animation pipeline remain.
- [ ] **REMAINING** Texture/mesh streaming, GPU resource lifetime management, device-loss handling, and graphics-memory budgets.
- [ ] **REMAINING** Vulkan graphics backend: Runtime currently targets MonoGame DesktopGL/OpenGL; Vulkan device/swapchain, shader, resource, presentation, and renderer integration are not implemented.
- [ ] **REMAINING** CUDA compute backend and Vulkan/CUDA resource interop. CUDA is a compute API, not a graphics presentation backend; hardware/runtime capability checks, interop, and a tested fallback path are absent.
- [ ] **REMAINING** Renderer validation across supported GPUs/drivers, resolutions, refresh rates, and graphics backends.
- [ ] **REMAINING** RenderDoc/PIX-friendly capture labels, GPU timing, frame debugger, and visual regression tests.

## 3. Asset pipeline and content production

- [x] **BASELINE** MonoGame content/resource loading and a resource manager are present.
- [x] **BASELINE** Game project/package validation and `.m3dgame` archive read/write tooling are present.
- [ ] **PARTIAL** Asset import copies source files safely into `assets/common/` and desktop builds validate XNB content paths; there is no versioned format-specific importer or conversion pipeline yet.
- [ ] **PARTIAL** Packages are written deterministically and imported assets are tracked by SHA-256; platform-specific cooking/compression, dependency graphs, and incremental conversion builds remain.
- [ ] **PARTIAL** Imported assets receive persistent IDs, project catalog metadata, rename redirects, and hash validation; source-specific import settings, automatic reimport, and migration workflows remain.
- [ ] **PARTIAL** Catalog validation checks safe asset paths, unique IDs/paths, content presence, size, hashes, and redirect targets; format-level scale/units/skeleton/material/texture-limit and budget validation remain.
- [ ] **REMAINING** Addressable/on-demand assets, bundle/chunk delivery, patching, and memory-residency controls.
- [ ] **REMAINING** Production localization pipeline for text, fonts, audio, subtitles, and locale-specific assets.

## 4. Physics and simulation

- [x] **BASELINE** Rigidbody force/impulse integration, gravity, drag, fixed-step stepping, and bounded catch-up.
- [x] **BASELINE** Box/sphere collision queries, raycasts, trigger/contact lifecycle events, and basic collision response.
- [ ] **PARTIAL** Collision solver: response is intentionally basic; oriented boxes use axis-aligned bounds, and advanced rigid-body dynamics are not implemented.
- [ ] **PARTIAL** Bidirectional 32-layer collision masks, raycast/overlap/sweep queries, and a uniform-grid collision broadphase are implemented; high-scale spatial acceleration and production contact stability remain.
- [ ] **REMAINING** Continuous collision detection, robust stacking/contact stability, and stress-tested numerical behavior.
- [ ] **REMAINING** Angular inertia/tensor support, contact-point angular impulses, joints/constraints, and solver iteration controls.
- [ ] **REMAINING** Production collider coverage (capsule, convex/non-convex mesh, terrain integration) and documented collision semantics.
- [ ] **REMAINING** Physics material/surface settings on static colliders, friction/restitution mixing policies, and deterministic outcomes where required.
- [ ] **PARTIAL** Raycast, overlap, and axis-aligned sphere/box sweep queries support layer filtering with persistent Runtime regression tests; continuous sweeps and oriented shape casts remain.
- [ ] **REMAINING** Physics determinism, replay/network suitability, and large-world precision strategy where required.

## 5. Animation and characters

- [x] **BASELINE** Animation clips/keyframes, playback states, looping, transitions, state-machine conditions, and completion notifications.
- [x] **BASELINE** Skeleton hierarchy, bind-pose data, bone sampling, bone attachments, and animation blending-layer APIs.
- [ ] **PARTIAL** Animation blender supports basic weighted/masked layer composition; production authoring, motion quality, and broad behavior are not yet demonstrated.
- [ ] **REMAINING** Import/cook pipeline for skeletal meshes, rigs, clips, events, and retargetable animation data.
- [ ] **REMAINING** Root motion, animation notifies/events, blend trees/spaces, additive-reference authoring, and interruption rules.
- [ ] **REMAINING** IK, constraints, aim/look-at, foot placement, ragdoll handoff, and animation/physics synchronization.
- [ ] **REMAINING** Animation compression, streaming, GPU skinning integration, and performance budgets for crowds.
- [ ] **REMAINING** Automated tests for sampling edges, state transitions, skeleton matrices, masks, blending modes, and animator lifecycle.

## 6. Audio and media

- [ ] **PARTIAL** Audio-player plugin has MonoGame sound/music playback, basic 3D emitters/listener, channels, and fade behavior; engine-wide integration and production validation are not established.
- [ ] **REMAINING** Audio authoring/mixing workflow, snapshots, buses/effects, ducking, voice limits, prioritization, and runtime diagnostics.
- [ ] **REMAINING** Streaming music/voice, compression/import, platform-specific codec behavior, and memory controls.
- [ ] **REMAINING** Spatial-audio quality, occlusion/reverb zones, listener switching, and audio-device loss/recovery.
- [ ] **REMAINING** Subtitle/localization timing and accessibility configuration tied to audio content.
- [ ] **PARTIAL** Streamed-video plugin uses LibVLC for local, HTTP/HLS/DASH, and live RTSP/HTTP playback; MonoGame texture presentation and cross-platform native runtime integration remain.

## 7. UI, input, and accessibility

- [x] **BASELINE** Low-level keyboard/mouse/gamepad input APIs.
- [ ] **PARTIAL** UI plugin provides basic HTML/CSS-like parsing, layout, drawing, and input handling; it is not evidence of a complete browser-grade or production UI framework.
- [ ] **REMAINING** Production widget/control library, layout/constraint system, navigation/focus model, localization, and UI animation.
- [ ] **REMAINING** Resolution/DPI scaling, safe-area support, controller/keyboard navigation, rebinding, and input-context arbitration.
- [ ] **REMAINING** Accessibility features: scalable text, contrast, screen-reader/accessibility hooks, subtitle controls, and remappable controls.
- [ ] **REMAINING** UI authoring/preview tools, automated interaction tests, and performance profiling.

## 8. World, terrain, and effects

- [ ] **PARTIAL** Heightmap terrain mesh, material hook, chunks, and distance-based visibility/LOD selection exist; chunk LOD currently does not rebuild or select lower-detail geometry.
- [ ] **REMAINING** Large-world terrain streaming, real geometric LOD, seam stitching, erosion/tools, foliage/vegetation, and terrain physics integration.
- [ ] **PARTIAL** Particle types, emitters, modifiers, and billboard rendering exist; scalable GPU simulation, batching, sorting, and stress evidence are missing.
- [ ] **REMAINING** Production environment systems such as sky/weather, water, vegetation placement, world streaming, and scene/biome authoring as target-game needs.
- [ ] **REMAINING** Visual effects authoring, GPU particle path, deterministic effects controls, and automated visual/performance tests.

## 9. Gameplay, AI, and scripting

- [x] **BASELINE** Character/prop APIs and basic reusable gameplay-oriented components are present.
- [ ] **PARTIAL** Behavior-tree and AI/LLM provider systems exist, but gameplay-quality navigation, perception, scheduling, repeatability, and production-scale validation are not established.
- [ ] **REMAINING** Navigation mesh/pathfinding, dynamic obstacle handling, crowd movement, and navigation authoring/debugging.
- [ ] **REMAINING** Gameplay animation/AI integration, perception and faction systems, and scalable AI update budgets.
- [ ] **PARTIAL** Visual scripting APIs now support code graphs, XML load/save, a GameObject component, reload, pin defaults, and an XML schema/example; visual editing/debugging and shipped-game behavior need end-to-end verification.
- [ ] **PARTIAL** Lua now executes through MoonSharp in Runtime and packaged Desktop Players; sandboxing, permissions, broader API bindings, hot reload diagnostics, and compatibility testing remain.
- [ ] **REMAINING** Production scripting sandbox/permissions, complete API bindings, diagnostics, and versioned script compatibility.
- [ ] **REMAINING** AI-provider failure handling, privacy/cost controls, offline behavior, content safety, and reproducible testing for AI-backed features.
- [ ] **PARTIAL** Marketplace, ComfyUI image, texture/material, and 3D object generation plugins are implemented as HTTP/provider integrations; marketplace search adapters, license verification, workflow validation, and offline fallback remain to mature.

## 10. Networking and multiplayer

- [ ] **PARTIAL** A TCP networking plugin provides connection/message primitives; this is not a complete real-time multiplayer stack.
- [ ] **REMAINING** Authoritative server model, replication/serialization schema, prediction, reconciliation, interpolation, rollback, and lag compensation as required by game types.
- [ ] **REMAINING** Reliable/unreliable channels, packet framing, congestion control, bandwidth budgets, reconnect, timeout, and loss/reordering tests.
- [ ] **REMAINING** Session/lobby/matchmaking, identity, permissions, moderation, telemetry, and service integration if online multiplayer is in scope.
- [ ] **REMAINING** Abuse resistance, transport security, input validation, privacy review, and network load/failure testing before shipping online play.

## 11. Editor and creator tools

- [x] **BASELINE** CLI operations for project creation/validation, scene and object authoring, assets, and Desktop package building are present.
- [x] **BASELINE** Package inspection/validation and a desktop Player/launch path are present.
- [ ] **REMAINING** Integrated visual editor with scene hierarchy, viewport manipulation, inspectors, asset browser, undo/redo, XML graph authoring UI, and play-in-editor.
- [ ] **REMAINING** Visual material/shader, animation, UI, terrain, particle, audio, and physics authoring workflows.
- [ ] **REMAINING** Debugger/profiler UI for frame time, GPU, memory, jobs, physics, animation, and network state.
- [ ] **REMAINING** Reliable content hot reload, editor crash recovery, autosave, collaboration/locking, and project migration tools.
- [ ] **PARTIAL** Complete HTML engine documentation and agent API reference are present, with XML schema/example and plugin contracts; tutorials, sample projects, and maintained limitations need expansion.

## 12. Platform, deployment, and operations

- [x] **BASELINE** Desktop package target and Windows Player publishing path are represented in the repository.
- [ ] **PARTIAL** Platform-build plugins advertise more targets than the GameStudio package builder proves; only the Desktop GameStudio build target was confirmed in the reviewed authoring path.
- [ ] **REMAINING** Define supported OS/CPU/GPU matrix and validate builds, input, graphics, audio, package loading, and updates on every supported configuration.
- [ ] **REMAINING** Console/mobile targets, signing, certification, store submission, suspend/resume, controller compliance, and platform-specific services if those targets are chosen.
- [ ] **PARTIAL** Web-build plugin exists, but its generated MonoGame/Three.js/Blazor path was not validated as a supported product target.
- [ ] **REMAINING** Shipping-grade packaging, installers, patch/update strategy, crash symbols, release channels, rollback, and reproducible release builds.
- [ ] **REMAINING** Telemetry/diagnostics opt-in, privacy policy implementation, crash dump handling, and live-operations support where required.

## 13. Quality, security, and release gates

- [x] **BASELINE** A test project covers GamePackage and GameStudio Core behavior and now references the Runtime project for persistent physics/layer/sweep regression tests.
- [ ] **PARTIAL** Runtime ECS, physics, lifecycle, additive/async scenes, animation, Lua, jobs, serialization, API compatibility, diagnostics, render graph, XML visual scripting, marketplace, ComfyUI, and streamed-video behavior have persistent or source-level tests; GPU PBR, UI, audio, networking, Player integration, and platform workflows still need broader suites.
- [ ] **PARTIAL** Unit/regression suites cover Runtime ECS, physics, scene lifecycle/additive/async scenes, animation, Lua, jobs, API compatibility, diagnostics, scene/prefab serialization, render graph scheduling, XML visual scripting, and plugin contracts; GPU rendering, UI, audio, networking, and remaining suites are incomplete.
- [ ] **REMAINING** Integration tests for import/cook, editor/CLI-to-package-to-Player, scene loading, audio, input, and supported-platform workflows.
- [ ] **REMAINING** Performance/load tests with agreed frame-time, memory, content-build, startup, and multiplayer budgets on representative hardware.
- [ ] **PARTIAL** Windows GitHub Actions CI restores, builds Release, runs the persistent test project, and uploads TRX results; multi-platform matrices, static checks, package validation, and release artifacts remain.
- [ ] **REMAINING** Fuzzing/property tests for parsers, packages, serialization, and network input; dependency/license/update review.
- [ ] **REMAINING** Release checklist for crash-free soak tests, compatibility, save migration, accessibility, localization, privacy, and recovery from failures.

## 14. Suggested completion order

1. Establish product scope, supported platforms, feature tiers, and measurable AAA acceptance/performance targets.
2. Expand Runtime-referencing tests and CI gates; close remaining correctness gaps in engine lifecycle, transforms, physics, animation, and package-to-Player execution.
3. Decide renderer and content-pipeline architecture; build a tested asset import/cook/resource-streaming path and production renderer foundations.
4. Implement integrated authoring/debugging/profiling tools and production audio/UI/animation workflows.
5. Choose whether online multiplayer, scripting, web/mobile/console, and advanced AI are product goals, then design and validate those systems before advertising support.
6. Run representative vertical slices and hardware/platform certification against the targets; keep this checklist updated with links to tests, issues, and acceptance evidence.

## Review evidence and limits

The review inspected repository documentation and the Runtime, GameStudio Core, GamePackage, Player, plugin, and test-project structure. Verification on 2026-12-03 included a full solution build (including MonoGame MGCB compilation of `Mono3DGameEngine.Player\Content\Effects\ForwardPbr.fx`) and 79 passing tests, including rendering camera/culling/queue/material regressions, Runtime ECS, physics, scene, animation, Lua, job-system, serialization, API compatibility, diagnostics, render graph, XML visual-script, marketplace, ComfyUI, and streamed-video tests. Relevant evidence includes `Mono3DGameEngine\Game\GameBase.cs`, `Graphics\Renderers.cs`, `Graphics\Material.cs`, `Graphics\SceneLighting.cs`, `Mono3DGameEngine.Player\Content\Effects\ForwardPbr.fx`, `Physics\Physics.cs`, `Animation\`, `Terrain\Terrain.cs`, `Terrain\TerrainChunk.cs`, `Scripting\Lua\LuaScript.cs`, `Plugins\Common\VideoPlayerPlugin.cs`, `Plugins\Common\AudioPlayerPlugin.cs`, `Plugins\Common\NetworkPlugin.cs`, `Plugins\Common\UISystemPlugin.cs`, `Mono3DGameEngine.GameStudio.Core\GameAuthoringService.cs`, `Mono3DGameEngine.Player\PackageSceneLoader.cs`, and `Mono3DGameEngine.GamePackage.Tests\Mono3DGameEngine.GamePackage.Tests.csproj`.

This is a source/documentation audit combined with focused runtime verification, not a full performance, platform, runtime, or security certification. A feature should be moved to `[x]` only when its agreed acceptance criteria are implemented and backed by relevant tests or platform evidence. The test project now references Runtime and GamePackage/GameStudio Core and executes persistent regression tests across those layers.
