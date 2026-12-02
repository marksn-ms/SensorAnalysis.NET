# Architecture review: KonMari of 2D, Sphere, and Space

**Date:** 21 September 2026  
**Scope:** `SensorAnalysis` 2D stack (`Core` / `Agents` / `App` / `Cli`), Sphere (`Sphere.Core` / `Sphere.App`), Space (`Space.Core` / `Space.App`), plus docs, tests, and CI.  
**Mode:** Suggestions only. No production code was changed for this review.

This is a take-it-all-out pass. Similar things are grouped by category. Each group says what to keep, what to combine so the three clients stay DRY, and what to thank and delete. Geometry cores should stay separate. The session spine (startup, recipe, watchers, export, recording, shell, docs) should not.

## North star

A researcher should be able to do the same kind of work in any client:

1. Open the app with no arguments and compose a test: world parameters, inhabitants, events, watchers.
2. Save that composition as a recipe document.
3. Replay it from the GUI or a headless runner with the same flags.
4. Record a video of the session when a visual host is present.
5. Capture watcher output so the implementation, not the host, decides what gets reported.

2D already pointed at that design when it dropped `--regime` / `--agents` in favor of recipe JSON. Sphere and Space have not inherited that spine. They copied the look of the shell and then reinvented a smaller, geometry-specific subset of the same ideas.

**Proposed rule:** process flags describe the *host session*. Recipe JSON describes the *world*. Watchers describe *what to measure*. Anything that is an inhabitant, event, initializer, or statistic belongs in one of those last two, never as a one-off CLI option.

---

## Scorecard: what you asked to review

| Concern | 2D App | 2D CLI | Sphere | Space |
|---|---|---|---|---|
| Compose world, inhabitants, events, watchers in UI | Yes (directive form + live metrics) | N/A (recipe editor via Notepad) | Partial (hard-coded directive kinds) | Partial (three directive kinds, initializer-heavy New World) |
| Same composition at startup | Recipe JSON + session flags | Recipe JSON + `--out` / `--edit` | No CLI, no recipe load at launch | No CLI, no save/load at all |
| Record session video (CLI or GUI) | GUI yes (`--record-video`, toolbar) | No (metrics only) | No | No |
| Architectural techniques extend to the others | Source of the pattern | Shares 2D recipe/runner | Parallel types, enum agents, scenario JSON | Parallel types, `WorldKind` populate, no exporter |
| Public/protected XML comments | Core/Agents yes (docs file). App mixed | `Program.cs` top comments only | Core types mostly documented. No `GenerateDocumentationFile`. App mostly undocumented | Core types mostly documented. No `GenerateDocumentationFile`. App VM/rendering gaps |
| User guide parity | README + DeveloperGuide + ExperimentExport (2D-shaped, and README CLI section is stale) | Same docs, now wrong vs code | README subsection only | README subsection only |
| Exception handling | Command-level `catch (Exception)` + MessageBox. No process-wide hook | No try/catch. Usage exit `2`. Runtime faults dump a stack | Typed IO/JSON catches in file commands | No file IO, no catch, no global hook |
| Watcher results capturable by implementation | `IWatcher` + CSV/JSON, but the host hard-codes the watcher list | Same hard-coded list, not in the recipe | Coverage samples only, enable-via-directive | Live text line, enable-via-directive, no export |
| Custom CLI for things that should be world/agent/watcher | Mostly gone. Session flags remain (correct). README and CI still advertise the old flag soup | Rejects legacy flags with exit `2` | None (also no startup control) | None (also no startup control) |

---

## 1. Session startup and command line

### What is on the table

**2D GUI** (`GuiStartupOptions`): first existing `*.json` is a recipe. Session flags are `--run`, `--exit-on-stop`, `--record-video [path]`, `--record-frames [dir]`, `--ticks` / `--auto-stop-ticks`, `--delay-ms`, `--frame-every`. Recording plus ticks implies auto-run and often exit-on-stop.

**2D CLI** (`SensorAnalysis.Cli/Program.cs`): recipe path (positional or `--recipe`), `--out`, `--edit`, `--help`. Legacy deployer flags (`--regime`, `--agents`, `--cols`, `--sigma`, …) are detected and refused. That is the right instinct.

**Sphere App / Space App:** empty `App.xaml.cs`. `Environment.GetCommandLineArgs` is never read. You cannot start a prepared test without clicking through New World and the deployment panel.

**README and CI still document the deleted CLI.** `.github/workflows/ci.yml` smoke step still runs `--trials 2 --ticks 20 --agents 5 --incidents 2 --agent-type RandomWalk`. The current CLI will print the refusal message and exit `2`. The published “Headless CLI” section in `README.md` is the old regime flag soup.

**CLI packages that spark no joy:** `System.CommandLine`, `Microsoft.Extensions.Hosting`, and `Microsoft.Extensions.Logging.Console` are referenced by the CLI project and unused. Parsing is a small hand-rolled loop. The App project likewise references DI/hosting/logging and never builds a host.

### Combine

Extract one **session flag parser** used by every executable:

```
<exe> [recipe.json]
     [--recipe PATH]
     [--run]
     [--ticks N]
     [--delay-ms N]
     [--record-video [PATH]]
     [--record-frames [DIR]]
     [--frame-every N]
     [--exit-on-stop]
     [--out DIR]
     [--edit]
     [--help]
```

Those flags are host concerns. They are allowed to stay on the command line.

The recipe document carries world geometry, seed, trials, tick budget, directive schedule, and watcher list. Sphere and Space get the same parser even before they grow a headless runner: `Sphere.App.exe belt.sphere.json --run --ticks 400 --record-video out.avi --exit-on-stop` should mean what it means in 2D.

`--ticks` on the GUI is auto-stop for the session. Recipe `ticks` is the experiment length. Keep both, document both. Do not invent `--agents`.

### Thank and delete

- Thank the regime CLI. It got Trust-paper batches running. Delete the README table and the CI smoke that still call it. The refusal path in `Program.cs` can stay one more cycle as a migration guard, then go.
- Thank `System.CommandLine` and the unused Microsoft.Extensions packages. They were a generic-host sketch. Delete the package references until a host actually exists.
- Do not add Sphere/Space flags for asteroid count, catalog id, geodesic `n`, or agent kind. Those belong in the recipe / New World / directives.

---

## 2. Persistence: too many documents for one idea

### What is on the table

| Document | Who uses it | What it stores |
|---|---|---|
| `ExperimentRecipe` | 2D GUI + CLI | World options, seed, trials, ticks, out dir, directive list |
| `ScenarioDocument` | 2D GUI Save/Open Scenario | Live entity snapshot (positions of agents/incidents) |
| `AppSettingsDocument` | 2D GUI last-used defaults | World options + directive log, overlapping the recipe |
| `SphericalScenarioDocument` | Sphere File menu | Versioned world options + directives (`*.sphere.json`) |
| Space | Nobody | No save, no open, no recipe |

Three 2D formats describe “how this world was set up.” Sphere has a cleaner single document. Space has none. Recipes do not list watchers. Sphere scenarios do, but only as `EnableCoverageWatcher` directives.

### Combine

One **session document** per geometry, same outer shape:

```json
{
  "version": 1,
  "geometry": "torus2d | sphere | space3",
  "title": "...",
  "seed": 42,
  "trials": 1,
  "ticks": 400,
  "out": "experiments/...",
  "world": { },
  "directives": [ ],
  "watchers": [ { "name": "Coverage", "sampleEveryTicks": 1 } ]
}
```

`world` is geometry-specific. Directives are named deployers plus parameter bags (2D already does this with `[DeployerParam]`). Watchers are a first-class list, not a directive kind and not a hard-coded array in `Program.cs` / `MainViewModel`.

Keep a *snapshot* format only if you truly need to freeze live positions mid-run. If the research workflow is “seed + directives reproduce the run,” thank `ScenarioDocument` and stop exposing it as a peer of Save Recipe. Last-used GUI defaults can be “the last recipe,” not a third schema (`AppSettingsDocument` vs `RecipeWorld` vs `WorldSettings` duplicate the same fields).

Sphere’s versioned `*.sphere.json` is the model to copy for Space. Space should gain Save/Open before it grows unique flags.

### Thank and delete

- Thank `ScenarioDocument` if recipe+seed is enough for reproducibility. Propose deleting the File menu pair, or renaming it clearly to “snapshot of living entities” so it is not confused with the recipe.
- Thank `AppSettingsDocument` as a staging cache. Fold it into the recipe serializer.
- Thank `DeployerRecipeCompat` aliases (`Random` → `Uniform`, `PlaceNear` → `Periodic`) once saved recipes are rewritten. Keep aliases only while old Trust recipes still exist.

---

## 3. World controls vs host controls vs initializers

### What is on the table

**2D `WorldOptions`:** title, grid, tile size, sensing profile, drain caps. Empty world; inhabitants arrive through directives. That is the pattern you asked to extend.

**Sphere `SphericalWorldOptions`:** radius, resolution `n`, default `r`/`c`, `StepSize`, drain. New World plants *default directives* in the App (`CreateDefaultDirectives`: five CooperativeSearch, coverage watcher, periodic incidents at tick 20). Core stays empty until those fire. Good. The defaults live in the App instead of a recipe, so CLI-equivalent startup cannot see them.

**Space `WorldOptions`:** mixes true world geometry (`CubesPerAxis`, `CubeSize`) with **population** (`Kind`, `AsteroidCount`, `AgentCount`, belt radii, `CatalogId`) and a **camera** knob (`FieldOfView`). `SimWorld` construction always calls `WorldInitializer.Populate`. Directives exist, but New World already filled the scene. That is a second, competing way to add inhabitants.

CatalogField is the right instinct: data in `Data/*.json`, not a startup flag. `WorldKind` as an initializer name is also fine if it is a *directive or recipe world block*, not a constructor side effect plus a pile of count properties.

### Combine

- World options: geometry, physics, sensing, drain. No agent counts. No camera.
- Initializers (`PlanetoidBelt`, `ToroidalStream`, `CatalogField`, Sphere default occupancy) become named recipe directives or a single `initializer` field in the world block, with their parameters as `[DeployerParam]` bags. `WorldKind.Empty` is the 2D-like path.
- View options (FOV, delay ms, follow, fly, centered) live on the host/session, persisted beside the recipe if you want them recalled, never on `WorldOptions`.

Space `FieldOfView` on `WorldOptions` is the clearest leak. Delay ms already lives on the 2D and Space toolbars and as `--delay-ms`. Sphere has no delay control at all. Same host flag, all three toolbars.

### Thank and delete

- Thank constructor-time `WorldInitializer.Populate` for making Space demos instantly interesting. Propose it become an optional directive so Empty + directives is the uniform story.
- Thank `TileShape` (`Rectangle` plus a comment about hexagons). It is copied in New World and never changes behavior. Delete it until a second tile geometry exists.

---

## 4. Domain twins (keep geometry, share contracts)

These types exist in parallel. They *should not* become one class. They *should* share a small contract vocabulary so techniques transfer.

| Idea | 2D | Sphere | Space |
|---|---|---|---|
| World | `SimWorld` | `SphericalWorld` | `SimWorld` (same name, different assembly) |
| Options | `WorldOptions` in `SimWorld.cs` | `SphericalWorldOptions` | `WorldOptions` |
| Inhabitant | `Agent` : `WorldObject` | `SphericalAgent` (sealed, enum `Kind`) | `Agent` : `WorldObject` |
| Event | `Incident` | `SphericalIncident` | `Incident` (+ parent body) |
| Observation | `AgentObservation` (relative disc, messages) | inlined in world/agent | `AgentObservation` (agents, bodies, incidents) |
| Tile index | `Tile[,]` | geodesic faces | `Tile[,,]` |
| Tick context | `WorldContext` | none (world methods) | `WorldContext` |
| Deploy | `IDeployer` + `[DeployerParam]` | `ISphericalDeployer` + enum directives | `Directive` + `DirectiveKind` enum |
| Watch | `IWatcher` | `_coverageWatcherEnabled` + sample list | `CoverageWatcherEnabled` + metric strings |
| Factory | `IAgentFactory` / `IDeployableFactory` | `SphericalAgentKind` switch | `RandomWalkAgent` only, constructed in initializer |

Sphere agents are the largest architectural fork. 2D and Space use subclass + `Decide`. Sphere uses an enum and a world-owned switch. That will not extend. A new Sphere strategy today means editing `SphericalWorld`, the directive record, and the App combo box.

Space still has only `RandomWalkAgent` in `Space.Core/Agents`. There is no `Space.Agents` project and no factory registry. 2D’s `BuiltinCatalog` is the pattern to copy, not to import.

`WorldObject.IsSelected` is a UI bit on the domain object in both 2D and Space. Selection belongs in the view model. Small, but it is the same leak twice.

### Combine (without merging worlds)

Introduce geometry-agnostic contracts the cores implement, or duplicate the *shapes* with the same names:

- `IAgentFactory<TAgent>` / deployable registry
- `IDeployer<TWorld>` with attributed options
- `IWatcher<TWorld>` with `Name`, `ColumnNames`, `Rows`, trial lifecycle
- Tick + seed + `Random` as the determinism story

Do not share `Vec2` / `SphereVector` / `Vec3`. Do share the rule: observations are observer-relative, worlds wrap, drain is a world policy.

Rename Sphere `StepSize` → `Velocity` (already TODO in three Sphere files) so the Agent vocabulary matches 2D.

### Thank and delete

- Thank `Viewport3DPrototype`. It proved Fibonacci centers, orbit camera, and a continuous sphere mesh. `Sphere.App` is the successor. Propose deleting the prototype project from `SensorAnalysis.sln` once any remaining camera/mesh snippets you still want have been copied (Space already has `OrbitCameraController`; Sphere App still inlines a similar camera).
- Thank Sphere’s enum `SphericalAgentKind` as a bootstrap. Replace with factories before a fourth behavior lands.
- Thank duplicate sphere-mesh builders (`Viewport3DPrototype.SphereMeshBuilder`, Sphere App `CreateSurfaceModel`, Space `MeshFactory.Sphere`). One small mesh helper in each 3D app is fine. Three copies of the same UV sphere is clutter.

---

## 5. Directives and deployment panels

### What is on the table

2D: reflection-driven form from `[DeployerParam]` / `[DeployableParam]`. Add / Apply due / Apply now. Multiple directives per tick. This is the technique that should extend.

Sphere: combo boxes of `SphericalDirectiveKind` and `SphericalAgentKind`, plus a handful of text boxes. `ISphericalDeployer` exists (`UniformAgentDeployer`, `PeriodicIncidentDeployer`) but the App still switches on enum rather than listing registered deployers.

Space: combo of three kinds (`DeployUniformAgents`, `DeployAsteroids`, `EnableCoverageWatcher`) and a count. No parameter bags. Initializer did most of the work already.

Two similarly named attribute catalogs in Core (`DeployerParamAttribute` and `DeployableParamAttribute`, plus two `*ParameterCatalog` classes) are related but not the same. That split is justified (deployer vs spawn type). Sphere and Space have neither.

### Combine

Every client’s deployment panel should bind to a registry:

1. List deployer names.
2. Build fields from attributes.
3. Store `{ atTick, deployer, parameters }` in the recipe.

Sphere/Space keep their own deployer implementations. They reuse the attribute + catalog types (move those attributes to a tiny shared contracts assembly if you do not want Sphere to reference 2D `Core`).

`EnableCoverageWatcher` is not a deployer. It is a watcher list entry. See §6.

---

## 6. Watchers and results output

### What is on the table

2D `IWatcher`: name, columns, rows, trial start/tick/end, `IDisposable`. `ExperimentExporter` writes `run-meta.json` + `metrics.csv` with prefixed columns. That is the publication path.

The **host** always attaches the same nine watchers (Coverage, Connectivity, Clearance, TrustTel, CrowdIntrusion, ProgressStall, LloydOccupancy, PheromoneField, BoidsPeel) in both CLI and GUI export. The recipe cannot say “only Coverage.” Trust-paper telemetry for boids/pheromone/Lloyd therefore always occupies columns, even in a random-walk coverage study.

`CoverageWatcher` lives in `Core/Metrics` (it knows 2D tiles). The other eight live in `Agents/Watchers`. That split is reasonable: coverage is a world statistic, TrustTel is a paper-specific agent statistic. The host still constructs both sets by hand instead of asking a catalog or the recipe. Move Coverage into the same registration list as the others so Sphere/Space can grow a geometry-local coverage watcher without copying the 2D class.

`IWatcher` extends `IDisposable`. Nothing calls `Dispose`. The extra interface is ceremony.

`ExperimentManifest` is 2D-grid shaped (`TileColumns`, `TileRows`). Sphere’s exporter is a one-off CSV (`tick,coverage,agents,active_incidents,last_drain`) with no JSON meta. Space writes a live text history in the UI and has no File → Export.

Sphere and Space model “turn coverage on” as a directive. Coverage is always computable. Sampling is a watcher policy, not a world mutation.

CLI exit codes: `0` success, `2` usage/missing recipe. There is no `3` for invalid recipe, no mapping from watcher outcomes, no GUI unattended exit code. “Response codes” in the research sense should be watcher columns and manifest fields, not ad hoc process codes. Process codes stay: 0 / 2 / 3 / 1 (unexpected).

### Combine

- Watcher catalog per geometry, named in the recipe.
- Shared export shape: `run-meta.json` (geometry-neutral: title, seed, trials, ticks, notes, world blob) + `metrics.csv` (prefixed columns). Sphere’s `SphericalMetricsExporter` and Space’s live strings become `IWatcher<TWorld>` implementations.
- GUI live metrics pin columns from the same catalog (2D already does this). Sphere/Space should pin, not concatenate text.
- Hosts attach only the watchers the recipe names. Default recipe can still name Coverage.

### Thank and delete

- Thank `EnableCoverageWatcher` as a way to avoid always-on sampling. Replace with recipe `watchers: ["Coverage"]`.
- Thank `IWatcher : IDisposable` if no watcher holds a file. Drop `IDisposable` or actually dispose after export.
- Thank hard-coded CLI watcher arrays. They guaranteed Trust metrics existed. They now fight “implementation directs how/what gets reported.”
- Thank `DeployRequest` (`Core/Deployment/DeployRequest.cs`). It is the old flat CLI bag (agent count, regime-ish type names, incident period). Nothing references it. Recipe directives replaced it. Delete it.

---

## 7. Video and frame recording

### What is on the table

2D: `FrameCapture`, `CanvasVideoRecorder`, `AviMjpegWriter` (managed MJPEG AVI, no ffmpeg). Toolbar checkboxes plus `--record-video` / `--record-frames`. Unattended GUI capture is real.

Sphere and Space: no capture, no flags, no menu.

CLI: no video, correctly, because there is no canvas. The user still wants “a command to record the session whether CLI or in App GUI.” The honest split:

- **Visual host** (the three WPF apps): `--record-video` / `--record-frames` always available, same names.
- **Headless CLI**: metrics export is the record of the *experiment*. Video of a canvas requires a visual host. Do not pretend `SensorAnalysis.Cli` can paint WPF off-screen until you add an offscreen capture host.

A fourth “capture runner” that launches the GUI unattended (`App.exe recipe.json --run --ticks N --record-video out.avi --exit-on-stop`) is already the 2D answer. Sphere and Space should grow that same host path rather than teaching the headless CLI to render.

### Combine

Move JPEG/AVI writing out of `SensorAnalysis.App` into a small shared capture helper the 3D apps can call with `RenderTargetBitmap` of `Viewport3D`. Session flags stay in the shared parser (§1). Frame cadence (`--frame-every`, `--delay-ms`) is host state.

### Thank and delete

Nothing here is dead in 2D. Sphere/Space simply never received the gift. Copy it; do not invent ffmpeg wrappers.

---

## 8. App shells (look the same, built three ways)

All three windows share File / Simulation / View, New / New… / Step / Run / Stop, a viewport, a right-hand inspector (Selection, Messages, Deployment, Metrics), and a status bar. Keyboard: F5 / Shift+F5 / F10 in each.

Then they diverge:

| Shell piece | 2D | Sphere | Space |
|---|---|---|---|
| Architecture | MVVM (`MainViewModel`, CommunityToolkit) | Code-behind `MainWindow.xaml.cs` | Code-behind `MainWindow.xaml.cs` |
| Delay ms | Yes | **Missing** | Yes |
| Record frames/video | Yes | No | No |
| Open/Save recipe or scenario | Recipe + Scenario | Scenario only | **Neither** |
| Export metrics | Yes | Yes (coverage CSV) | **No** |
| Run Experiment (batch from GUI) | Yes | No | No |
| Follow / Centered | Centered | Centered | Follow + Fly + FOV |
| Default occupancy | Empty + user directives (settings restore) | App-injected default directives | `WorldInitializer` |

Sphere’s MainWindow also owns mesh generation, camera math, coverage heatmap, hit testing, and directive forms. Space split camera/mesh into `Rendering/`, which is the better 3D shape. Sphere should follow Space’s rendering split. Both should follow 2D’s MVVM split for commands and dialogs.

`WorldOptionsDialog` exists three times with the same TryParse / Summary / CanAccept pattern. Keep geometry-specific fields. Share the dialog *behavior* (validation, seed, accept/cancel) or at least the same field labels so the user guide can say “New World (options)” once.

### Combine

A shared shell is optional and later. **A shared menu contract is now:**

- File: New, New…, Open Recipe, Save Recipe, Export Metrics, Exit. (Snapshot open/save only if you keep snapshots.)
- Simulation: Step, Run, Stop, Apply due, Apply now. Run Experiment if the geometry has a runner.
- View: geometry-specific camera. Host recording checkboxes live on the toolbar next to Delay ms in every client.
- Help: User guide (same section list, see §10).

### Thank and delete

- Thank code-behind as the way Sphere and Space got a viewport on screen quickly. Propose migrating commands to a view model when the recipe/CLI spine lands, not as a pure cosmetics refactor.
- 2D App’s unused `Microsoft.Extensions.DependencyInjection` / `Hosting` / `Logging.Console`: thank the generic-host sketch, delete the references. `App.xaml.cs` is empty in all three clients.

---

## 9. XML documentation

| Project | `GenerateDocumentationFile` | Character |
|---|---|---|
| `SensorAnalysis.Core` | Yes | Public surface is largely `<summary>`-complete (~90%+). Gaps cluster on deployer option properties and `IDeployer` boilerplate. |
| `SensorAnalysis.Agents` | Yes | Type summaries exist; factories and `Decide` overrides are often silent. Roughly half the public members lack XML. |
| `SensorAnalysis.App` / `Cli` / Sphere / Space | No | Mixed. Many `public` dialog VM properties and rendering helpers have no XML |
| Tests | N/A | Fine |

`Directory.Build.props` does not turn documentation on. Sphere.Core and Space.Core comments are already pretty good; they just do not fail the build when a new public member ships silent.

2D `WorldOptions` lives at the bottom of `SimWorld.cs`. Space gave options its own file. Prefer the Space file layout. Missing docs hide more easily in kitchen-sink files.

### Combine

In `Directory.Build.props` for `src/**`: `GenerateDocumentationFile=true`, `NoWarn` empty, treat CS1591 as a warning (then error once the backlog is cleared). Apps document every `public`/`protected` type and member, including WPF code-behind constructors and dialog view-models. Internal rendering helpers can stay internal.

### Thank and delete

Nothing. This is fill-in work, not deletion. Skip generating XML for test assemblies.

---

## 10. User guides

There are no per-client user guides. Everything a user might need is either a README subsection, `docs/DeveloperGuide.md` (how to add a 2D agent/deployer/watcher), or `docs/ExperimentExport.md` (2D CSV schema). Sphere and Space cannot be operated from those files. The README CLI section contradicts `Program.cs`. Space is the only client with an in-window help block (`CameraHelp` on the main view). That is the right idea in the wrong place: camera bindings belong in user-guide §11 for every client, not only as a paragraph on one viewport.

### Combine

Add three user guides with the **same section outline**, so an operation learned in one document is findable in the others:

1. What this client is (topology, units, what a tick means)
2. Quick start (build, run, first New World)
3. Command line and unattended capture (identical flag table, geometry-specific recipe example)
4. New World options (table of fields)
5. Inhabitants, events, and directives (how to add, apply, remove)
6. Watchers and live metrics
7. Run, step, delay, camera/view
8. Record video and frames
9. Save/open recipe (and snapshot, if kept)
10. Export results (`run-meta.json` / `metrics.csv`)
11. Keyboard and mouse
12. What is *not* a command-line flag (pointer to directives, world options, watchers)
13. Troubleshooting and exit codes

Keep `DeveloperGuide.md` as the *author* guide (add agent, deployer, watcher) with a short “Sphere” and “Space” subsection that says “same interfaces, these assemblies.” Keep `ExperimentExport.md` as the schema spec once the exporter is shared.

File menu **Help → User Guide** in each app should open that client’s document (or a packaged HTML copy). If you can find an operation in `docs/UserGuide-2D.md` §5, you should find the Sphere analogue in `docs/UserGuide-Sphere.md` §5 even if the answer is “not in this geometry yet.”

### Thank and delete

- Thank the README as the only Sphere/Space manual. After the three guides exist, slim the README to highlights plus links. The stale Headless CLI / Regimes tables should not survive the slim.

---

## 11. Exception handling

No client installs `DispatcherUnhandledException` or `AppDomain.CurrentDomain.UnhandledException`.

| Host | Pattern |
|---|---|
| 2D GUI | Broad `catch (Exception)` around recipe load, video save, export. MessageBox. Unattended recipe failure shuts down the app |
| 2D CLI | Uncaught. Bad JSON crashes. Missing file is a polite exit `2`. `LaunchNotepad` can throw `InvalidOperationException` |
| Sphere GUI | Filter `IOException`, `InvalidDataException`, `JsonException` on open; `IOException` on save/export; `ArgumentOutOfRangeException` on New World mesh |
| Space GUI | No try/catch. Failures (catalog load, bad options) would bubble to WPF |

Cores: Space `SimWorld` validates `CubesPerAxis` / `CubeSize`. 2D `SimWorld` is more permissive. Sphere scenario load validates version and radius. Recipe load throws `InvalidOperationException` on unknown deployers. The one Core catch-all is `DeployableCapabilities.SupportsNearAnchor`, which swallows `Exception` when probing a factory. That is a soft capability probe. Keep it narrow and documented, not a model for GUI catches.

### Combine

A written policy, then the same host wrapper:

1. Cores throw typed exceptions. No MessageBox, no `Console.WriteLine` for errors.
2. GUI commands catch those types, show one MessageBox, leave the previous world in place.
3. CLI `Main` catches, writes `stderr`, returns `2` (usage), `3` (recipe/scenario invalid), `1` (unexpected).
4. Each `App` constructor hooks dispatcher/unhandled exceptions to a log file under the experiment folder plus a MessageBox. Unattended `--exit-on-stop` uses the same exit codes as CLI.
5. Do not swallow in tick loops. A watcher that throws should fail the run.

Sphere’s typed catches are the GUI model to copy. 2D’s `catch (Exception)` is too wide. Space needs the same file-command armor once Save/Open exists.

---

## 12. Tests, solutions, and CI

- `SensorAnalysis.sln` is 2D + Viewport3DPrototype. Sphere and Space are separate `.slnx` files. `dotnet test` on the main sln never sees their tests. CI restore/build/test follows the main sln, then a **broken** CLI smoke.
- Tests are core-heavy and good for 2D strategies. No App UI tests. Sphere tests are essentially geodesic/scenario. Space tests cover Vec3, physics, catalog. No recipe round-trip for Sphere/Space because there is no shared recipe.
- Coverage exists and is tested via export. What is untested is recipe-selected watcher subsets.

### Combine

One solution for CI that includes all three cores, all three apps, CLI, and tests. Keep `.slnx` as optional filtered views if Visual Studio convenience matters. Fix the smoke to `SensorAnalysis.Cli recipe.json --out ./smoke-out` with a tiny committed recipe. Add one smoke recipe per geometry once those runners exist.

---

## Thank and delete (summary)

These earned their keep. They no longer spark joy as *current* architecture.

| Item | Why it existed | Proposal |
|---|---|---|
| `Viewport3DPrototype` | Prove Viewport3D + Fibonacci sphere | Delete the project after harvesting any mesh/camera bits not already in Sphere/Space |
| Regime CLI flags + README/CI copies | Trust-paper overnight batches | Already refused in code. Delete docs and CI smoke. Keep refusal one release |
| `System.CommandLine` + unused Microsoft.Extensions packages | Generic host / fancy parser sketch | Delete package references |
| `ScenarioDocument` as a peer of Recipe | Save the living canvas | Merge into recipe or relabel as snapshot and hide from the default File menu |
| `AppSettingsDocument` | Remember last New World | Last recipe path is enough |
| `EnableCoverageWatcher` directive kind | Optional sampling | Watcher list on the recipe |
| `DeployRequest` | Flat CLI parameter bag | Unreferenced. Delete. |
| `WorldOptions.FieldOfView` | Convenient New World field | View/session state |
| Population counts on Space `WorldOptions` | Instantly pretty demos | Initializer directive parameters |
| `TileShape` | Future hex worlds | Delete until hex exists |
| `IWatcher : IDisposable` | Copy-paste lifecycle | Drop or honor |
| Sphere `SphericalAgentKind` switch | Fast first three behaviors | Factory registry |
| Hard-coded nine-watcher arrays | Guarantee Trust columns | Recipe-selected catalog |
| Three overlapping 2D world DTOs (`RecipeWorld`, `WorldSettings`, `ScenarioDocument` grid fields) | Incremental features | One world block |

Do **not** delete: recipe-driven 2D CLI, `[DeployerParam]` UI, `AviMjpegWriter`, CatalogField JSON, geodesic index, Space physics, Trust agent strategies. Those still spark joy.

---

## What you did not ask, and should

These are the holes around the request.

1. **Solution topology and CI.** Three solutions plus a smoke test that calls deleted flags means “green” does not mean “the three clients work.”
2. **Watcher catalog split without a catalog.** Coverage lives in Core. Paper watchers live in Agents. Neither is named by the recipe. The hole is registration, not a missing file.
3. **Logging.** Packages were added and never used. Either a real `ILogger` in hosts or no packages. Cores should stay log-free aside from the radio/message log, which is domain, not diagnostics.
4. **Determinism contract.** Seed + recipe must be enough. Space initializers that sample `world.Random` are fine. UI-only FOV must not affect ticks. Recording fps derived from delay ms must not affect ticks (2D already uses delay only for the timer and AVI header).
5. **Units and vocabulary.** 2D `Velocity` vs Sphere `StepSize`. 2D `CommRange` vs Sphere `CommunicationRange`. “Inhabitant” in Space UI comments vs `Agent` in code. Pick the 2D names.
6. **Selection and camera as domain state.** `IsSelected` on `WorldObject`. FOV on world options. Follow is a view flag (good in Space). Keep view state out of cores.
7. **Plugin story.** 2D documents `IAgentFactory` registration. Sphere/Space cannot add a strategy without editing enums and App XAML. The developer guide needs a per-geometry “where to register” that is the same *kind* of paragraph.
8. **Threading.** All three apps tick on `DispatcherTimer`. CLI ticks synchronously. Cancellation exists on `SimulationRunner` and is unused by CLI. Batch Run Experiment on the GUI thread will freeze the 2D UI for large trials.
9. **Exit codes vs watcher outcomes.** Do not encode “cleared by tick 200” as `Environment.Exit(4)`. Put it in CSV. Use process codes only for host success/failure.
10. **Help and keyboard tables.** F5/F10 exist but are not documented uniformly. Space adds WASD fly and Home/F. User guides §11 should be the single list.
11. **Catalog data provenance.** `mid-belt-mba-classified.json` is an embedded JPL slice. The user guide should say where it came from, that it is a test field, and how to replace it. That is the anti-flag pattern done right. Document it.
12. **Shared contracts assembly vs “reference 2D Core.”** Sphere and Space were split so Trust 2D stays frozen. Do not add a Sphere→Core2D reference just to reuse `IWatcher`. A small `SensorAnalysis.Abstractions` (attributes, recipe envelope, watcher/deployer interfaces, session flags) is the extension joint. Geometry cores stay ignorant of WPF and of each other.
13. **Default occupancy philosophy.** 2D starts empty. Sphere plants research defaults in the App. Space plants a solar-system diorama in the constructor. Pick one: empty world + optional named initializer in the recipe. Researchers comparing geometries should not fight three different notions of “New.”
14. **Radio/messages.** 2D has a real inbox `Transmit` plus a narrated `RadioTrafficLog`. Sphere has relay messages. Space has `WorldMessage` strings. If communication algorithms are in scope for Sphere/Space, the 2D inbox model is the one to extend, not the log string.
15. **Versioning.** Sphere scenarios have `CurrentVersion = 1` and reject mismatch. Recipes do not. Add `version` before three geometries write files.

---

## Suggested implementation order (still no code in this pass)

1. Fix CI smoke to a recipe file. Delete stale README CLI flags. Do not restore a watcher that already exists in `Core/Metrics`.
2. Write the three user-guide skeletons with identical headings (even if Sphere/Space sections say “not yet”).
3. Shared session flag parser + recipe envelope. Wire Sphere and Space `App` to load a document at startup (`--run`, `--ticks`, `--record-video`, `--exit-on-stop`).
4. Space Save/Open. Move FOV and population counts off `WorldOptions`. CatalogField stays a named initializer.
5. Watcher catalog on the recipe. Shared exporter. Remove `EnableCoverageWatcher` as a directive.
6. Video capture helper used by all three visual hosts.
7. `GenerateDocumentationFile` + CS1591 for `src`. Exception policy hooks.
8. Factory/deployer registry on Sphere and Space. Then delete enum switches.
9. Thank-and-delete pass: prototype project, unused packages, duplicate DTOs, `TileShape`.

The joy test for later changes: if a knob appears as a CLI flag, a World Options field, *and* a directive, two of those should go.
