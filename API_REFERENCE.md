# Mono3DGameEngine API Reference

## Table of Contents
1. [Core Systems](#core-systems)
2. [Scene Management](#scene-management)
3. [Graphics & Rendering](#graphics--rendering)
4. [Asset Pipeline](#game-project-asset-pipeline)
5. [Physics](#physics)
6. [Jobs](#jobs)
7. [Utilities](#utilities)

---

## Core Systems

### Time
**Namespace:** `Mono3DGameEngine.Core`

Static class providing time-related functionality.

**Properties:**
- `float DeltaTime` - Time elapsed since last frame in seconds
- `float TotalTime` - Total elapsed game time in seconds
- `int FPS` - Current frames per second
- `float TimeScale` - Time scale multiplier (default: 1.0)

**Example:**
```csharp
// Rotate based on delta time
Transform.Rotate(new Vector3(0, 90, 0) * Time.DeltaTime, Space.World);

// Slow motion effect
Time.TimeScale = 0.5f;
```

---

### Input
**Namespace:** `Mono3DGameEngine.Core`

Static class for centralized input management.

**Properties:**
- `Vector2 MousePosition` - Current mouse position
- `Vector2 MouseDelta` - Mouse movement since last frame
- `int ScrollWheelDelta` - Scroll wheel movement
- `Vector2 LeftThumbStick` - Left gamepad thumbstick
- `Vector2 RightThumbStick` - Right gamepad thumbstick
- `float LeftTrigger` - Left trigger value
- `float RightTrigger` - Right trigger value

**Keyboard Methods:**
- `bool IsKeyDown(Keys key)` - Key is currently held
- `bool IsKeyUp(Keys key)` - Key is currently up
- `bool IsKeyPressed(Keys key)` - Key was just pressed this frame
- `bool IsKeyReleased(Keys key)` - Key was just released this frame

**Mouse Methods:**
- `bool IsLeftMouseDown()` - Left button held
- `bool IsLeftMousePressed()` - Left button just pressed
- `bool IsLeftMouseReleased()` - Left button just released
- `bool IsRightMouseDown()` - Right button held
- `bool IsRightMousePressed()` - Right button just pressed
- `bool IsRightMouseReleased()` - Right button just released
- `bool IsMiddleMouseDown()` - Middle button held

**GamePad Methods:**
- `bool IsButtonDown(Buttons button)` - Button is held
- `bool IsButtonPressed(Buttons button)` - Button just pressed
- `bool IsButtonReleased(Buttons button)` - Button just released

---

### Screen
**Namespace:** `Mono3DGameEngine.Core`

Static class for screen and display information.

**Properties:**
- `int Width` - Screen width in pixels
- `int Height` - Screen height in pixels
- `float AspectRatio` - Width / Height
- `Vector2 Center` - Center point of screen
- `bool IsFullScreen` - Get/Set fullscreen mode
- `bool VSync` - Get/Set vertical sync

**Methods:**
- `void SetResolution(int width, int height)` - Change resolution
- `Vector2 ScreenToNormalized(Vector2 screenPos)` - Convert to 0-1 range
- `Vector2 NormalizedToScreen(Vector2 normalizedPos)` - Convert from 0-1 range

---

## Engine Diagnostics

### EngineLogger and EngineDiagnostics
**Namespace:** `Mono3DGameEngine.Core`

`EngineDiagnostics` combines `EngineConfiguration` and `EngineLogger`. Logs carry
UTC timestamp, level, category, message, and optional exception. Add custom
`IEngineLogSink` implementations for files, telemetry, or in-game consoles.
`MinimumLevel` filters output and `MaxHistoryEntries` bounds retained history.
`EngineApiRegistry` validates semantic API ranges and tracks deprecated APIs.
`CaptureCrash` records exceptions; `ExportHistoryJson` exports structured history;
`RegisterUnhandledExceptionHandler` installs an AppDomain crash hook.
`EngineConfiguration.TargetFps` validates 1-240, while `EnvironmentName` identifies
the deployment environment. `GameBase.Diagnostics` exposes these services.

---

## Render Graph

### RenderGraph
**Namespace:** `Mono3DGameEngine.Graphics`

The render graph declares typed texture/render-target/depth/buffer resources and
named passes. Passes declare reads/writes, which drives dependency ordering,
undeclared-resource validation, duplicate-writer rejection, and cycle detection.
It also tracks draw calls per pass and frame. `CompileAndExecute` performs the
compiled pass order; `Compile` validates without executing; `ResetFrame` clears
per-frame draw-call counters.

The current graph is a CPU scheduling foundation; GPU resource allocation,
deferred/forward feature tiers, batching, and instancing remain separate. The
Runtime currently uses MonoGame DesktopGL/OpenGL; it does not provide a Vulkan
backend. CUDA is a compute API rather than a graphics API, and CUDA execution or
Vulkan/CUDA resource interop is not implemented. `GameBase.Graphics.PreferMultiSampling`
can request multisampling before device creation; actual support/sample count is
backend and driver dependent.

### Frustum culling
**Namespace:** `Mono3DGameEngine.Graphics`

`Camera.ViewFrustum` caches the world-space frustum for the current view and
projection matrices. `MeshRenderer` checks each model-mesh bounding sphere, and
`PrimitiveRenderer` checks its local primitive bounds, before submitting draws.
`RenderCulling.TransformBounds` conservatively transforms a local sphere,
including non-uniform scale, and `RenderCulling.IsVisible` tests it against a
`BoundingFrustum`. Each renderer resets `LastFrameDrawCalls` and
`LastFrameCulledMeshes` at the start of its draw call. Draw-call counts reflect
mesh-part/effect-pass submissions. These are CPU frustum checks only; occlusion
culling, GPU batching, and instancing are not provided.


---

## Game Project Asset Pipeline

### AssetCatalogService
**Namespace:** `Mono3DGameEngine.GameStudio`

`GameAuthoringService.AddAsset(projectDirectory, sourceFile, assetPath)` imports a
source file under `assets/common/`, assigns a persistent GUID, and records size
and SHA-256 in the project-only `.m3d-asset-catalog.json`. The catalog is excluded
from `.m3dgame` payloads. Asset paths are project-relative and cannot escape the
common asset root.

- `GameAsset Import(string projectDirectory, string sourceFile, string assetPath)`
- `GameAsset Rename(string projectDirectory, string assetId, string newAssetPath)` — preserves ID and records the old path as a redirect.
- `string ResolvePath(string projectDirectory, string assetId)`
- `bool TryResolveId(string projectDirectory, string assetPath, out string? assetId)` — resolves current paths and renamed-path redirects.
- `IReadOnlyList<GameAsset> Validate(string projectDirectory)` — validates catalog entries against actual files and hashes.

`GameProjectService.Validate`, package packing, and desktop builds validate any
present asset catalog. Existing uncatalogued project assets remain packable.
This foundation copies original bytes; it does not convert image/model/audio
formats or implement platform-specific cooking, dependency tracking, or streaming.

---

## Entity Component System

### EntityWorld
**Namespace:** `Mono3DGameEngine.ECS`

`EntityWorld` provides entity IDs with generation guards, generic component storage,
component removal, stable entity-index queries, and disposal safety. It is an
in-process data-oriented foundation; it does not yet replace the GameObject/component
model or provide parallel system scheduling.

```csharp
using var world = new EntityWorld();
EntityId entity = world.CreateEntity();
world.AddComponent(entity, new Position { X = 10f });
foreach ((EntityId id, Position position) in world.Query<Position>())
    position.X += 1f;
world.DestroyEntity(entity);
```

---

## Jobs

### JobSystem
**Namespace:** `Mono3DGameEngine.Jobs`

`GameBase.Jobs` provides a fixed worker pool and an explicit main-thread action queue.
Jobs are scheduled by priority (`High`, `Normal`, `Low`) and return a `JobHandle<T>`
whose `Task` contains the result or exception. Cancel a handle or pass a
`CancellationToken`; worker actions must observe the token to stop cooperatively.

Use `PostToMainThread` from background work to enqueue game/graphics mutations.
`GameBase` drains this queue at the start of each update, and other hosts can call
`DrainMainThreadQueue` explicitly from the thread that created the system. Exceptions
from dispatched actions propagate to the drain caller. Disposing `GameBase`'s job
system during content unload cancels queued/active jobs and joins workers, so long-
running worker actions must honor cancellation.

**Example:**
```csharp
JobHandle<string> load = game.Jobs.Schedule(
    token => LoadData(token), JobPriority.High, cancellationToken);

_ = load.Task.ContinueWith(task =>
{
    if (task.Status == TaskStatus.RanToCompletion)
        game.Jobs.PostToMainThread(() => ApplyData(task.Result));
}, TaskScheduler.Default);
```

---

## Scene Management

### SceneManager
**Namespace:** `Mono3DGameEngine.Scene`

Manages multiple scenes and transitions.

**Properties:**
- `Scene CurrentScene` - Currently active scene

**Methods:**
- `void RegisterScene(string name, Scene scene)` - Register a scene
- `void LoadScene(string name)` - Load and activate a scene
- `Scene GetScene(string name)` - Get scene by name
- `void LoadAdditiveScene(string name)` - Activate a secondary scene
- `void UnloadAdditiveScene(string name)` - Deactivate a secondary scene
- `IReadOnlyCollection<Scene> AdditiveScenes` - Active additive scenes
- `Task<Scene> LoadSceneAsync(string name, Func<CancellationToken, Task<Scene>> loader, CancellationToken)` - Async primary scene streaming
- `Task<Scene> LoadAdditiveSceneAsync(string name, Func<CancellationToken, Task<Scene>> loader, CancellationToken)` - Async additive scene streaming
- `Task UnloadAdditiveSceneAsync(string name, CancellationToken, Func<Scene, Task> unloadAction)` - Coordinated additive unload

Registration requires a non-empty unique name and a non-null scene instance;
registering the same name/instance twice is idempotent, while name collisions
and registering one instance under multiple names throw. Loading the active
scene is a no-op. Transitions clear their pending request before invoking
lifecycle callbacks. If `OnExit` throws, the previous scene's `OnEnter` is
called to restore it. If the next scene's `OnEnter` throws, the previous scene's
`OnEnter` is also called to restore it. Callback and restoration failures are
reported together. Additive scenes receive `OnEnter` when loaded and `OnExit`
when unloaded; they update and draw alongside the current primary scene. The
primary scene cannot be loaded additively, and repeated loads/unloads are
idempotent.

---

### Scene
**Namespace:** `Mono3DGameEngine.Scene`

Base class for game scenes.

**Properties:**
- `string Name` - Scene name
- `List<GameObject> GameObjects` - All GameObjects in scene

**Methods:**
- `void AddGameObject(GameObject gameObject)` - Add object to scene
- `void RemoveGameObject(GameObject gameObject)` - Remove object from scene
- `GameObject FindGameObjectWithTag(string tag)` - Find first object with tag
- `List<GameObject> FindGameObjectsWithTag(string tag)` - Find all objects with tag

**Virtual Methods:**
- `void OnEnter()` - Called when scene becomes active
- `void OnExit()` - Called when scene is deactivated
- `void Initialize()` - Initialize scene
- `void LoadContent()` - Load scene content
- `void Update(GameTime gameTime)` - Update scene logic
- `void Draw(GameTime gameTime)` - Render scene

**Serialization:**
- `SceneSerializer.Serialize(Scene scene)` - Serialize a scene to deterministic JSON
- `SceneSerializer.Deserialize(string json, string sceneName)` - Restore a scene
- `SceneSerializer.SerializePrefab(GameObject root)` - Create a reusable prefab template

`SceneSerializer.Serialize` writes JSON for scene objects,
transforms, hierarchy, active state, and supported Runtime components.
`SceneSerializer.Deserialize` restores the scene and rejects malformed JSON,
duplicate object names, and unsupported component types. `Prefab` captures a
GameObject hierarchy and `Instantiate(scene)` creates a fresh hierarchy attached
to the target scene.

---

### GameObject
**Namespace:** `Mono3DGameEngine.Scene`

Base entity in the game world.

**Properties:**
- `string Name` - GameObject name
- `string Tag` - Tag for grouping/finding objects
- `bool IsActive` - Active state
- `Scene Scene` - Parent scene
- `bool IsDestroyed` - Whether destruction has begun/completed
- `Transform Transform` - Position, rotation, scale

**Methods:**
- `T AddComponent<T>()` - Add component of type T
- `T GetComponent<T>()` - Get first component of type T
- `List<T> GetComponents<T>()` - Get all components of type T
- `void RemoveComponent(Component component)` - Remove component
- `void Destroy()` - Destroy this GameObject

Components initialize when added. If initialization fails, the component is
removed, its `Destroy()` cleanup hook is called, and the original initialization
exception is rethrown (or both failures are reported if cleanup also fails).
Removal detaches the component even if its cleanup throws. Destroying a
GameObject is idempotent, detaches it from its scene, cleans up all components,
and reports component cleanup failures together. Destroyed objects cannot
receive new components or be added to scenes. Components added during an update
begin updating on the next frame; components removed before their turn are
skipped.

---

### Transform
**Namespace:** `Mono3DGameEngine.Scene`

Handles position, rotation, and scale.

**Properties:**
- `Vector3 Position` - World position
- `Quaternion Rotation` - Rotation as quaternion
- `Vector3 EulerAngles` - Rotation as euler angles (degrees)
- `Vector3 Scale` - Scale
- `Vector3 Forward` - Forward direction vector
- `Vector3 Right` - Right direction vector
- `Vector3 Up` - Up direction vector
- `Matrix WorldMatrix` - World transformation matrix
- `Transform Parent` - Parent transform

**Methods:**
- `void Translate(Vector3 translation, Space relativeTo = Space.World)`
- `void Rotate(Vector3 eulerAngles, Space relativeTo = Space.World)`
- `void RotateAround(Vector3 point, Vector3 axis, float angle)`
- `void LookAt(Vector3 target, Vector3 up)`
- `void SetParent(Transform parent)`

---

### Component
**Namespace:** `Mono3DGameEngine.Scene`

Base class for GameObject components.

**Properties:**
- `GameObject GameObject` - Parent GameObject
- `Transform Transform` - Shortcut to GameObject.Transform
- `bool IsEnabled` - Enable/disable component

**Virtual Methods:**
- `void Initialize()` - Called when added to GameObject
- `void Update(GameTime gameTime)` - Called every frame
- `void Draw(GameTime gameTime)` - Called every frame for rendering
- `void Destroy()` - Called when removed

---

## Graphics & Rendering

### Camera
**Namespace:** `Mono3DGameEngine.Graphics`

3D perspective camera.

**Properties:**
- `static Camera Main` - Main camera reference
- `float FieldOfView` - FOV in radians
- `float NearPlane` - Near clipping plane
- `float FarPlane` - Far clipping plane
- `Matrix ViewMatrix` - View transformation matrix
- `Matrix ProjectionMatrix` - Projection matrix, refreshed when the graphics viewport aspect ratio changes
- `BoundingFrustum ViewFrustum` - Cached world-space view frustum

Field of view must be finite and between 0 and PI radians. The near plane must
be positive and less than the far plane; the far plane must exceed the near plane.

**Methods:**
- `Ray ScreenPointToRay(Vector2 screenPoint)` - Convert screen to ray
- `Vector3 ScreenToWorld(Vector3 screenPoint)` - Screen to world space
- `Vector3 WorldToScreen(Vector3 worldPoint)` - World to screen space

---

### FirstPersonCamera
**Namespace:** `Mono3DGameEngine.Graphics`

First-person camera controller.

**Properties:**
- `float MoveSpeed` - Movement speed (default: 5.0)
- `float LookSpeed` - Mouse look sensitivity (default: 0.002)

**Controls:**
- W/A/S/D - Move
- E/Space - Up
- Q/Ctrl - Down
- Right Mouse + Drag - Look

---

### PrimitiveRenderer
**Namespace:** `Mono3DGameEngine.Graphics`

Renders geometric primitives.

**Properties:**
- `PrimitiveType Type` - Shape type (Cube, Sphere, Cylinder, Cone, Plane)
- `Color Color` - Render color
- `bool Wireframe` - Render as wireframe
- `bool CastShadows` / `bool ReceiveShadows` - Submit geometry to the single directional shadow map or receive shadows in the built-in PBR effect
- `Effect Effect` - Optional custom effect; takes precedence over `Material.Shader.Effect`
- `int LastFrameDrawCalls` / `int LastFrameCulledMeshes` - Per-renderer frame counters

Transparent materials use alpha blending/depth-read state and restore prior graphics state. Two-sided materials disable face culling; wireframe and two-sided modes can be combined. `CastShadows` and `ReceiveShadows` participate in the single built-in directional shadow map when using a compatible effect.

**Example:**
```csharp
var renderer = gameObject.AddComponent<PrimitiveRenderer>();
renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
renderer.Color = Color.Red;
```

---

### MeshRenderer
**Namespace:** `Mono3DGameEngine.Graphics`

Renders 3D models using model-bone transforms, per-mesh bounding-sphere culling,
and either BasicEffect materials or a supplied custom effect.

**Properties:**
- `Model Model` - 3D model to render
- `Material Material` - Material uniforms and texture inputs
- `Effect Effect` - Custom shader effect; takes precedence over `Material.Shader.Effect`
- `Color Color` - Tint color
- `bool CastShadows` - Cast into the built-in single directional shadow map
- `bool ReceiveShadows` - Receive shadows when using a compatible effect; built-in PBR is supported
- `int LastFrameDrawCalls` / `int LastFrameCulledMeshes` - Per-renderer frame counters

For custom effects, the renderer supplies `World`, `WorldInverseTranspose`, `View`, `Projection`, and `CameraPosition` when those parameters exist. Material values are bound to matching shader parameters by conventional names: `BaseColor`, `DiffuseColor`, `DiffuseTexture`/`Texture`, `Metallic`, `Roughness`, `NormalMap`, `SpecularMap`, `EmissiveMap`, `Emission`, and `TextureScale`/`TextureOffset`, along with enabled-map flags. The scene-light contract is `AmbientColor`, `DirectionalLightCount`, `DirectionalDirections[3]`, `DirectionalColors[3]`, `PointLightCount`, `PointPositionRanges[4]`, `PointColorIntensities[4]`, `PointAttenuations[4]`, `SpotLightCount`, `SpotPositionRanges[4]`, `SpotDirectionOuterCos[4]`, `SpotColorIntensities[4]`, and `SpotAttenuations[4]`; matching uniforms are set when present. Missing optional parameters are ignored; a parameter with a matching name but incompatible type is an effect/shader authoring error. Custom shaders are responsible for implementing their own lighting, texture sampling/color-space behavior, PBR response, and shadows.

Scene ambient and up to three directional lights are applied to BasicEffect. The Player content pipeline also provides a built-in forward metallic/roughness effect, loaded with `game.ResourceManager.LoadForwardPbrShader()` and assigned to `material.Shader`. It implements GGX direct lighting and supports up to 3 directional and 4 each point/spot lights, with base-color, derivative-based tangent-space normal, specular, and emissive maps when their corresponding `Use*Map` flags are enabled.

```csharp
var material = new Material("Paint")
{
    DiffuseColor = Color.White,
    Metallic = 0.15f,
    Roughness = 0.35f,
    DiffuseTexture = game.ResourceManager.LoadTexture("Textures/Paint")
};
material.Shader = game.ResourceManager.LoadForwardPbrShader();
material.SetParameter("Exposure", 1.0f);
meshRenderer.Material = material;
``` `BasicEffect` does not use this PBR path. The built-in effect applies an ACES-style display tone curve and supports an `Exposure` shader parameter (default `1`). It receives the single directional shadow map generated for the scene; this uses a fixed 1024x1024 camera-centered projection and basic depth comparison. Cascades, PCF filtering, shadow fitting controls, BasicEffect shadow reception, floating-point HDR targets, and full configurable color management are not implemented; validate the result against target content. Scene drawing submits opaque renderers first and sorts transparent renderers back-to-front by their GameObject transform position. Transparent materials use alpha blending and depth-read state, then restore prior graphics state. `Material.DoubleSided` disables face culling for that draw and restores the previous rasterizer state.

### ShadowMapRenderer
**Namespace:** `Mono3DGameEngine.Graphics`

The built-in Player forward effect can receive a camera-centered 1024x1024 shadow map from the first enabled `DirectionalLight` with `CastShadows = true`. Mesh and primitive renderers cast by default; `ReceiveShadows` can disable reception. Only the built-in/custom effects that sample the documented shadow uniforms display the map. This starter path has fixed extent and bias, no cascades or PCF, no alpha-tested cutouts, and no BasicEffect reception.

### IRenderQueueComponent
**Namespace:** `Mono3DGameEngine.Scene`

Implement this interface on a `Component` to participate in `Scene.Draw` ordering:
`IsTransparent` selects opaque or transparent phase, and `RenderSortPosition`
provides the world-space sort origin. Without a main camera, queued components
retain scene/component insertion order. Built-in mesh and primitive renderers
implement this contract.

### Lighting

#### DirectionalLight
Directional light (like sun). The built-in Player PBR effect supports up to three enabled directional lights per scene.

**Properties:**
- `Color Color` - Light color
- `float Intensity` - Light intensity
- `bool CastShadows` - Allow the first enabled scene directional light to generate the built-in shadow map
- `Vector3 Direction` - Light direction

#### PointLight
Point light (emits in all directions). The built-in Player PBR effect supports up to four enabled point lights per scene, using range fade and inverse-polynomial attenuation.

**Properties:**
- `float Range` - Maximum range
- `float Attenuation` - Light falloff

#### SpotLight
Cone-shaped light. The built-in Player PBR effect supports up to four enabled spot lights per scene; its cone uses a smooth outer-angle fade.

**Properties:**
- `float Range` - Maximum range
- `float SpotAngle` - Cone angle in degrees
- `float Attenuation` - Light falloff
- `Vector3 Direction` - Light direction

#### AmbientLight
Uniform ambient lighting.

---

## Physics

### Collider
**Namespace:** `Mono3DGameEngine.Physics`

Base class for colliders.

**Properties:**
- `bool IsTrigger` - Is this a trigger?
- `Vector3 Center` - Center offset
- `int Layer` - Collision layer index from 0 through 31 (default: 0)
- `uint CollisionMask` - Layers this collider accepts (default: all layers)

Two colliders interact only when each collider's mask includes the other's
layer. A filtered-out pair ends any previously active overlap and emits the
matching exit event. Raycasts accept a layer mask independently of collider
collision masks.

**Events:**
- `CollisionEnter`, `CollisionStay`, `CollisionExit` - Non-trigger overlap lifecycle
- `TriggerEnter`, `TriggerStay`, `TriggerExit` - Trigger overlap lifecycle

Each event receives the other `Collider`. Register colliders only after adding
them to a `GameObject`; disabled colliders and inactive game objects stop
participating in collision checks and receive an exit event for active overlaps.

`PhysicsWorld.Raycast(ray, out hit, maxDistance, layerMask)` filters by the
collider's `Layer`; the default mask includes every layer. Collision filtering
is bidirectional: both colliders must accept the other's layer.

**Methods:**
- `bool Intersects(Collider other)` - Check intersection
- `BoundingBox GetBoundingBox()` - Get bounding box
- `BoundingSphere GetBoundingSphere()` - Get bounding sphere

---

### BoxCollider
Box-shaped collider.

**Properties:**
- `Vector3 Size` - Box dimensions

---

### SphereCollider
Sphere-shaped collider.

**Properties:**
- `float Radius` - Sphere radius

---

### Rigidbody
Physics simulation component.

**Properties:**
- `Vector3 Velocity` - Current velocity
- `Vector3 AngularVelocity` - Rotational velocity
- `float Mass` - Object mass
- `float Drag` - Linear drag
- `float AngularDrag` - Angular drag
- `float Restitution` - Bounciness from 0 (inelastic) to 1 (elastic)
- `float StaticFriction` - Static friction coefficient
- `float DynamicFriction` - Sliding friction coefficient
- `bool UseGravity` - Apply gravity?
- `bool IsKinematic` - Is kinematic?
- `Vector3 Gravity` - Gravity vector

**Methods:**
- `void AddForce(Vector3 force)` - Apply force
- `void AddImpulse(Vector3 impulse)` - Apply impulse
- `void AddTorque(Vector3 torque)` - Apply torque

Forces and torques accumulate until the next enabled, non-kinematic update and
are integrated using elapsed seconds. Impulses change velocity immediately.
Mass must be positive; drag must be non-negative; restitution must be in [0, 1].
Friction coefficients must be finite and non-negative. Colliders without a
rigidbody use default friction coefficients of 0.6 (static) and 0.4 (dynamic).
When two bodies collide, the solver uses the greater restitution value.

**Example:**
```csharp
var rb = gameObject.AddComponent<Rigidbody>();
rb.Mass = 2.0f;
rb.UseGravity = true;
rb.AddForce(new Vector3(0, 10, 0));
```

---

### PhysicsWorld
Manages physics simulation and collisions.

**Methods:**
- `void RegisterCollider(Collider collider)` - Register collider
- `void UnregisterCollider(Collider collider)` - Unregister collider
- `int Step(float deltaTime)` - Advance physics using fixed substeps
- `void CheckCollisions()` - Check all collisions
- `bool Raycast(Ray ray, out RaycastHit hit, float maxDistance, uint layerMask)` - Cast ray against selected layers
- `bool SphereCast(Vector3 origin, float radius, Vector3 direction, out RaycastHit hit, float maxDistance, uint layerMask)` - Sweep a sphere
- `bool BoxCast(BoundingBox box, Vector3 direction, out RaycastHit hit, float maxDistance, uint layerMask)` - Sweep an axis-aligned box
- `List<Collider> OverlapSphere(BoundingSphere sphere, uint layerMask)` - Query colliders intersecting a sphere
- `List<Collider> OverlapBox(BoundingBox box, uint layerMask)` - Query colliders intersecting a box

`FixedTimeStep` defaults to 1/60 second, and `MaxSubsteps` defaults to 8.
Collision checks use a fixed-size uniform 3D grid to generate candidate pairs;
candidate bounds that share cells are narrowed using existing collider bounds,
events, and collision-mask rules. `InterpolationAlpha`
reports the remaining accumulator fraction. Each registered active collider's
rigidbody is integrated once per substep, even when it has multiple colliders.
Collision layers range from 0 to 31. Collider masks default to all layers and
filter contacts bidirectionally; raycast and overlap-query masks default to all
layers. Overlap queries return registered, active colliders in registration
order; sphere colliders use their world bounding sphere and box colliders use
their world axis-aligned bounding box. Queries do not apply pairwise collision
masks. Detached and destroyed game objects are excluded from simulation and
queries.

Raycasts use sphere bounds for sphere colliders and return the closest hit's
surface normal in `RaycastHit.Normal`. SphereCast and BoxCast return the closest
layer-filtered AABB/sphere sweep hit; BoxCast currently supports axis-aligned
boxes and does not account for swept angular rotation. Non-trigger box and sphere overlaps also
receive basic penetration correction and normal-velocity impulses when at least
one collider has a non-kinematic `Rigidbody`; a basic tangential friction impulse
is also applied. This is not a full rigid-body solver: angular collision
impulses, continuous collision detection, and oriented-box contacts are not
supported, and box contacts use axis-aligned bounds.

---

## Animation

### AnimationClip and BoneAnimation
An `AnimationClip` stores per-bone position, rotation, and scale keyframes.
Keyframes are sampled in time order; missing channels preserve the skeleton's
bind-pose component when sampled through an `Animator`.

### AnimationController and AnimationStateMachine
`AnimationController` manages named clips and playable states, including
looping, playback speed, completion events, and crossfades. An
`AnimationStateMachine` can select states using parameters and transition
conditions; its `StateChanged` event reports the selected state.

### Skeleton and Animator
`Skeleton` stores a parent-before-child bone hierarchy, local bind transforms,
inverse bind transforms, and the final skinning matrices. `Animator.SetSkeleton`
assigns a clone, and `Animator.Play` starts a named animation state. Bone
attachments follow the animated bone during the animator's late update.

### AnimationBlender
Animation layers are composited in insertion order. Layers support per-bone
masks and override, additive (relative to the supplied reference/bind pose),
and multiplicative composition. With `Animator.UseBlender` enabled, the active
controller pose is the base pose and active layers are applied over it.

---

## Visual Scripting, Generation, and Media Plugins

### VisualScriptXml and VisualScriptComponent
- `VisualScriptXml.Load(string xml)` - Load a human-readable XML graph.
- `VisualScriptXml.LoadFile(string path)` - Load and validate an XML graph file.
- `VisualScriptXml.Save(VisualScript script)` - Serialize a graph to XML.
- `VisualScriptComponent.LoadXml(string xml)` / `LoadXmlFile(string path)` - Attach a graph to a GameObject.
- `VisualScriptComponent.Reload()` - Reload the source file.

Use `docs/visual-script.xsd` and `docs/examples/agent-visual-script.xml` as agent authoring contracts.

### MarketplacePlugin
- `SearchAsync(provider, query, limit, cancellationToken)` - Search registered open-asset providers.
- `DownloadAssetAsync(asset, destinationDirectory, cancellationToken, verifyLicense)` - Download and write a license sidecar.
- Built-in providers: Poly Haven, Kenney, and OpenGameArt discovery.

### ComfyUI Plugins
- `ComfyImageGenerationPlugin.GenerateImageAsync(workflow, cancellationToken, clientId)`
- `ComfyMaterialGenerationPlugin.GenerateTextureAsync/GenerateAndWriteAsync(...)`
- `ComfyObjectGenerationPlugin.GenerateObjectAsync/GenerateAndWriteAsync(...)`

Set shared data key `ComfyUIServerUrl` to the ComfyUI server URL. Generation submits ComfyUI workflow JSON, polls history, and downloads outputs.

### StreamedVideoPlayerPlugin
- `LoadSource(VideoSource source)` - Register a local, HTTP, HLS/DASH, or live RTSP/HTTP source.
- `Play(sourceId)`, `Pause()`, `Resume()`, `Stop()` - Playback controls.
- `SetVolume(int)`, `Seek(long milliseconds)`, `TakeSnapshot(...)` - Volume, position, and frame snapshot controls.

---

## Utilities

### MathUtils
**Namespace:** `Mono3DGameEngine.Utils`

Math utility functions.

**Methods:**
- `float Lerp(float a, float b, float t)` - Linear interpolation
- `Vector3 Lerp(Vector3 a, Vector3 b, float t)` - Vector lerp
- `float SmoothStep(float a, float b, float t)` - Smooth interpolation
- `float MoveTowards(float current, float target, float maxDelta)`
- `Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta)`
- `float Clamp(float value, float min, float max)`
- `Vector3 Clamp(Vector3 value, Vector3 min, Vector3 max)`
- `float Repeat(float value, float max)` - Wrap value
- `float PingPong(float value, float max)` - Ping-pong between 0 and max
- `float ToRadians(float degrees)`
- `float ToDegrees(float radians)`
- `float Distance(Vector3 a, Vector3 b)`
- `float DistanceSquared(Vector3 a, Vector3 b)`

---

### RandomUtils
**Namespace:** `Mono3DGameEngine.Utils`

Random number generation.

**Properties:**
- `float Value` - Random float between 0-1
- `bool Bool` - Random boolean

**Methods:**
- `void SetSeed(int seed)` - Set random seed
- `int Range(int min, int max)` - Random int
- `float Range(float min, float max)` - Random float
- `T Choose<T>(params T[] items)` - Random element
- `void Shuffle<T>(T[] array)` - Shuffle array

---

### DebugDraw
**Namespace:** `Mono3DGameEngine.Utils`

Debug visualization utilities.

**Methods:**
- `void Initialize(GraphicsDevice graphicsDevice)` - Initialize system
- `void SetFont(SpriteFont font)` - Set debug font
- `void Begin()` - Begin drawing
- `void End()` - End drawing
- `void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1f)`
- `void DrawRectangle(Rectangle rect, Color color, float thickness = 1f)`
- `void DrawFilledRectangle(Rectangle rect, Color color)`
- `void DrawText(string text, Vector2 position, Color color)`
- `void DrawFPS(Vector2 position)` - Draw FPS counter

---

### ResourceManager
**Namespace:** `Mono3DGameEngine.Resources`

Asset loading and caching.

**Methods:**
- `T Load<T>(string assetName)` - Load any resource
- `Texture2D LoadTexture(string assetName)` - Load texture
- `Model LoadModel(string assetName)` - Load 3D model
- `Effect LoadEffect(string assetName)` - Load shader effect
- `Shader LoadForwardPbrShader()` - Load the Player's compiled `Effects/ForwardPbr` effect, cached as a shader wrapper
- `void Unload(string assetName, Type type)` - Unload specific resource
- `void UnloadAll()` - Unload all resources
- `bool IsLoaded(string assetName, Type type)` - Check if loaded

---

## Complete Example

```csharp
using Mono3DGameEngine.Game;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Physics;
using Mono3DGameEngine.Core;
using Microsoft.Xna.Framework;

public class MyGame : GameBase
{
    protected override void Initialize()
    {
        base.Initialize();
        
        var scene = new MyGameScene();
        SceneManager.RegisterScene("Main", scene);
        SceneManager.LoadScene("Main");
        scene.Initialize();
    }
}

public class MyGameScene : Scene
{
    public override void Initialize()
    {
        // Camera
        var cameraObj = new GameObject("Camera");
        cameraObj.Transform.Position = new Vector3(0, 5, 10);
        cameraObj.AddComponent<Camera>();
        cameraObj.AddComponent<FirstPersonCamera>();
        AddGameObject(cameraObj);
        
        // Player
        var player = new GameObject("Player");
        player.Transform.Position = new Vector3(0, 2, 0);
        var playerRenderer = player.AddComponent<PrimitiveRenderer>();
        playerRenderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        playerRenderer.Color = Color.Blue;
        
        var rb = player.AddComponent<Rigidbody>();
        rb.UseGravity = true;
        
        var collider = player.AddComponent<SphereCollider>();
        collider.Radius = 0.5f;
        
        AddGameObject(player);
        
        // Ground
        var ground = new GameObject("Ground");
        ground.Transform.Scale = new Vector3(50, 1, 50);
        var groundRenderer = ground.AddComponent<PrimitiveRenderer>();
        groundRenderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
        groundRenderer.Color = Color.Green;
        AddGameObject(ground);
        
        base.Initialize();
    }
    
    public override void Update(GameTime gameTime)
    {
        // Game logic here
        if (Input.IsKeyPressed(Keys.Space))
        {
            var player = FindGameObjectWithTag("Player");
            var rb = player?.GetComponent<Rigidbody>();
            rb?.AddImpulse(new Vector3(0, 5, 0));
        }
        
        base.Update(gameTime);
    }
}
```
