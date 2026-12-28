# Test Helper — Quick Reference

Covers the attributes, constraints, comparers, statistics APIs, and runtime utilities of the `com.nowsprinting.test-helper` package.

Out of scope:

- Replacing `UnityEngine.Random` with a test double — use the `com.nowsprinting.test-helper.random` package
- Finding and operating UI GameObjects — use the `com.nowsprinting.test-helper.ui` package

Package: `com.nowsprinting.test-helper` (<https://github.com/nowsprinting/test-helper>)
Assumes **v1.6.4** or later.
If the package is not in `Packages/packages-lock.json`, ask the user to install it instead of writing the test without it.
If an API described here fails to compile, check the resolved version of the package in `Packages/packages-lock.json`; if it is older, ask the user to upgrade it.

Add `TestHelper` to Assembly Definition References to use attributes and constraints.
Add `TestHelper.RuntimeInternals` to also use `SceneManagerHelper`, `ScreenshotHelper`, and `PathHelper`.

---

## Attributes

### Scene setup

| Goal                                                    | Solution                                                        |
|---------------------------------------------------------|-----------------------------------------------------------------|
| Load an existing scene before the test                  | `[LoadScene("Assets/path/to/Scene.unity")]` on the test method  |
| Create a new empty scene before the test                | `[CreateScene]` on the test method                              |
| Include a scene not in Build Settings for player builds | `[BuildScene("Assets/path/to/Scene.unity")]` on the test method |

- Paths can be relative to the test class file: `"../../Scenes/MyScene.unity"`
- `[LoadScene]` and `[CreateScene]` run after `OneTimeSetUp` and before `SetUp`
- If you need to load a scene programmatically during the test, use `SceneManagerHelper.LoadSceneAsync(path)` combined with `[BuildScene]`
- Any test that creates a `GameObject` or instantiates a prefab (`new GameObject()`, `Object.Instantiate`) needs `[CreateScene]` or `[LoadScene]` — without one, the objects are created in whatever scene the editor currently has open and leak across tests.
  This is not specific to visual verification tests.

### Asset loading

| Goal                                       | Solution                                 |
|--------------------------------------------|------------------------------------------|
| Load an asset into a field before the test | `[LoadAsset("path")]` on a private field |

Must call `LoadAssetAttribute.LoadAssets(this)` from `[OneTimeSetUp]`.

```csharp
[LoadAsset("Assets/Tests/Prefabs/Cube.prefab")]
private GameObject _prefab;

[OneTimeSetUp]
public void OneTimeSetUp() => LoadAssetAttribute.LoadAssets(this);
```

### Game View

| Goal                                | Solution                                                                                                       |
|-------------------------------------|----------------------------------------------------------------------------------------------------------------|
| Focus the Game View before the test | `[FocusGameView]`                                                                                              |
| Set a custom resolution             | `[GameViewResolution(400, 200, "WQVGA")]` — wait one frame to apply if not using `[CreateScene]`/`[LoadScene]` |
| Show or hide Gizmos                 | `[GizmosShowOnGameView(true)]` on the test method only                                                         |

**CI resolution**: To fix the GameView resolution in CI, pass test-helper CLI arguments in Unity's startup parameters rather than hardcoding it in test code:

```
-testHelperGameViewResolution "WQVGA"                       # matched against the resolution's display name (case-insensitive), not the enum identifier — e.g. FullHD needs "Full HD", FourK_UHD needs "4K UHD"
-testHelperGameViewWidth 400 -testHelperGameViewHeight 200  # or explicit pixels
```

### Skip conditions

| Goal                          | Solution                                   |
|-------------------------------|--------------------------------------------|
| Skip in `-batchmode`          | `[IgnoreBatchMode("reason")]`              |
| Skip in Editor window mode    | `[IgnoreWindowMode("reason")]`             |
| Skip for older Unity versions | `[UnityVersion(newerThanOrEqual: "2022")]` |
| Skip for newer Unity versions | `[UnityVersion(olderThan: "2019.4.0f1")]`  |

### Timing

| Goal                                    | Solution                                    |
|-----------------------------------------|---------------------------------------------|
| Change `Time.timeScale` during the test | `[TimeScale(2.0f)]` on the test method only |

- Put `[TimeScale]` on tests that wait for animations to finish, so the animations play faster and the test runs in less time.
- For test methods that depend on animation timing or other timing-sensitive conditions that may cause instability on slow CPUs, apply `[Category("IgnoreCI")]`.

### Screenshots and video (Play Mode only — do not use in Edit Mode)

| Goal                                              | Solution                                          |
|---------------------------------------------------|---------------------------------------------------|
| Take a screenshot after the test completes        | `[TakeScreenshot]` on the test method             |
| Take a screenshot at a specific point in the test | `await ScreenshotHelper.TakeScreenshotAsync()`    |
| Record video while the test runs                  | `[RecordVideo]` (requires Instant Replay package) |

- `[TakeScreenshot]` works with sync `[Test]`, async `[Test]`, and `[UnityTest]` — no need to make the method async just to use it.
- Saved to `<Application.persistentDataPath>/TestHelper/Screenshots/<TestName>.png` by default.
  The absolute path is recorded in the NUnit test result as the `Screenshot` property — read it from there instead of composing the path by hand (the file name is sanitized, and gets a `_1`, `_2` … suffix when one test saves several).
- Do not override the resolution or the output directory — let the test run at whatever the environment provides: command line arguments may specify them, e.g., in a CI environment.
- To verify a `Button`'s selectable state (normal, highlighted, pressed, selected, disabled) by image analysis, change the state, wait for the `fadeDuration` of the `Button`'s Color Tint transition, then capture: the tint cross-fades to the state's color over that duration.

```csharp
await Task.Delay(TimeSpan.FromSeconds(button.colors.fadeDuration)); // real time — the Color Tint fade ignores Time.timeScale
await ScreenshotHelper.TakeScreenshotAsync();
```

> [!WARNING]
> When combining `[TakeScreenshot]` with `[CreateScene]`:
>
> - Declare `[TakeScreenshot]` **above** `[CreateScene]`.
>   Both implement `IOuterUnityTestAction`, and NUnit runs `AfterTest` in source declaration order — `[CreateScene]`'s `AfterTest` unloads the scene it created, so a `[TakeScreenshot]` declared below it captures an already-unloaded scene.
>   (`[LoadScene]` does not unload in `AfterTest`, so order doesn't matter there.)
> - Pass `[CreateScene(camera: true)]`.
>   The default `camera: false` leaves no camera to clear the GameView, and a Screen Space Overlay `Canvas` doesn't clear the background itself, so the previous test's rendered frame stays visible in the new screenshot.

```csharp
[Test]
[TakeScreenshot]              // before [CreateScene] — its AfterTest unloads the scene
[CreateScene(camera: true)]   // camera clears the GameView; without it the previous test's frame remains
public async Task MyScene_SomeState_Screenshot() { ... }
```

> [!WARNING]
> `[TakeScreenshot]` captures **after `TearDown` has run**, not at the end of the test method body.
> If `TearDown` destroys GameObjects or unloads the scene, the screenshot will be empty — call `await ScreenshotHelper.TakeScreenshotAsync()` inside the test method instead.

> [!IMPORTANT]
> **Exception**: when the resolution itself is part of the test condition (e.g., verifying element positions at a specific viewport size), apply `[GameViewResolution]` on the test method.
> CI runs at a constrained screen resolution and a standalone Player cannot change its resolution at run time, so a resolution-pinned test should also carry `[Category("IgnoreCI")]` and `[UnityPlatform]` restricted to the desktop editors:

```csharp
[Test]
[LoadScene(ScenePath)]
[GameViewResolution(400, 200, "WQVGA")]
[Category("IgnoreCI")]
[UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.WindowsEditor, RuntimePlatform.LinuxEditor)]
public async Task MyScene_SomeLayout_At400x200_Screenshot() { ... }
```

---

## Constraints

Using these custom constraints requires both `using TestHelper.Constraints;` and `using Is = TestHelper.Constraints.Is;`: the alias alone misses constraints that are extension methods of `ConstraintExpression`, e.g., `WithinContainer` after `Is.All` or `Is.Not`.

| Goal                                        | Constraint                              |
|---------------------------------------------|-----------------------------------------|
| Assert a `UnityEngine.Object` was destroyed | `Assert.That(actual, Is.Destroyed)`     |
| Assert it was NOT destroyed                 | `Assert.That(actual, Is.Not.Destroyed)` |

### Layout constraints

These implement the layout assertion tests.
Choose the constraint by the expected result:

| Goal                                                  | Constraint                                            |
|-------------------------------------------------------|-------------------------------------------------------|
| A dialog/popup/root panel is within the screen bounds | `Assert.That(rootPanel, Is.WithinScreen)`             |
| An element is fully within its parent container       | `Assert.That(element, Is.WithinContainer(container))` |
| No pair in a collection overlaps                      | `Assert.That(elements, Is.Not.Overlapping)`           |
| Text does not overflow its own `RectTransform`        | `Assert.That(element, Is.Not.TextOverflowing)`        |

When the expected result is "the user can actually reach this element", use `GameObjectFinder` of the `com.nowsprinting.test-helper.ui` package with `reachable: true` (optionally with a paginator) instead: it proves the element is on screen and not covered by another element.

Before asserting, settle layout with `Canvas.ForceUpdateCanvases()` then `await Awaitable.NextFrameAsync()` — the former rebuilds pending layout/graphic geometry (rect sizes, text metrics); the latter waits for a real render pass, which is what a raycast reachability check needs, since a newly activated/deactivated `Graphic`'s `CanvasRenderer.depth` stays unset until then and `GraphicRaycaster` silently skips any candidate whose `depth == -1` — `ForceUpdateCanvases()` alone does not assign it.

`Overlapping` and `TextOverflowing` match when the defect is present, so the form you actually write is the negated one (`Is.Not.Overlapping`, `Is.Not.TextOverflowing`) — don't write `Is.Overlapping` meaning "no overlap".

`WithinScreen` targets a screen's top-level, dynamically-positioned container (dialog, popup, context menu) — the one actually at risk of clipping past the screen edge.
Elements nested inside it are checked against their **parent container** with `WithinContainer`, not against the screen again.

**Modifiers**

| Modifier                            | Applies to             | Effect                                                                                                                                                        |
|-------------------------------------|------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `.Within(px)`                       | all four               | Tolerance in pixels, default `0.5f`, negative values clamp to 0                                                                                               |
| `.Horizontally()` / `.Vertically()` | `WithinContainer` only | Narrow the check to one axis; calling both is equivalent to neither (both axes checked)                                                                       |
| `.Ignoring(group)`                  | `Overlapping` only     | Exclude pairs where both members belong to `group`; a member is still checked against elements outside the group; call repeatedly to register multiple groups |

```csharp
Assert.That(card, Is.WithinContainer(viewport).Horizontally().Within(2f));
Assert.That(cards, Is.Not.Overlapping.Ignoring(ignoredGroup).Within(2f));
Assert.That(flavorText, Is.Not.TextOverflowing.Within(1f));
```

**Accepted `actual` types**: `RectTransform`, `GameObject`, or `Component` (resolved via its `GameObject`).
A value that can't be resolved throws `ArgumentNullException`/`ArgumentException` rather than reporting a non-match — otherwise a negated constraint (`Is.Not.WithinScreen`) would vacuously pass on `null`.

**Usage notes**

- `Is.Not.Overlapping` takes a **collection**; a single `RectTransform`/`GameObject`/`Component`, or a collection with fewer than 2 elements, throws `ArgumentException`.
  Pass even a two-element comparison as an array: `new[] { a, b }`.
- `Is.TextOverflowing` only looks at a `Text`/`TMP_Text` on the resolved `RectTransform`'s **own** `GameObject` — passing a parent throws `ArgumentException`.
  When applying it over a collection, filter down to elements that actually carry a text component first.
- `Is.All.<constraint>` applies a constraint to every item of a collection, e.g. `Is.All.WithinScreen`.
- Without `Canvas.ForceUpdateCanvases()` (see the layout settling above), `Is.Not.TextOverflowing` fails with "has not been laid out; call `Canvas.ForceUpdateCanvases()` before asserting".

**What these constraints do not see**: they compare axis-aligned bounding boxes of the four world corners only — `RectMask2D` clipping, `Canvas.enabled`, `CanvasGroup.alpha`, and `activeInHierarchy` are ignored (geometry only).
A rotated element is over-approximated by its AABB.
All three Canvas render modes (Overlay / Camera / World Space) are supported.

To verify an element is not clipped by a `RectMask2D`, pass the mask's `RectTransform` as the `WithinContainer` container, guarded by `Assume.That` — the constraint itself doesn't know whether masking is even in effect, so a passing `WithinContainer` on an unmasked container proves nothing about clipping:

```csharp
Assume.That(containerGo.GetComponent<RectMask2D>(), Is.Not.Null); // Without RectMask2D, a failing WithinContainer does not mean clipping — elements outside the bounds are still rendered
Assert.That(image, Is.WithinContainer(containerRectTransform));
```

---

## Comparers

| Goal                                                                                       | Comparer                                                       |
|--------------------------------------------------------------------------------------------|----------------------------------------------------------------|
| Compare two `Texture2D` perceptually using FLIP                                            | `new FlipTexture2dEqualityComparer(meanErrorTolerance: 0.01f)` |
| Compare two strings as equivalent XML (order-insensitive, ignores comments and whitespace) | `new XmlComparer()`                                            |

```csharp
Assert.That(actual, Is.EqualTo(expected).Using(new XmlComparer()));
```

`FlipTexture2dEqualityComparer` requires the `FlipBinding.CSharp` NuGet package and `ENABLE_FLIP_BINDING` scripting symbol.

---

## Statistics APIs

The `TestHelper.Statistics` namespace of the `TestHelper` assembly.
Use it to verify statistical properties of a SUT that consumes a pseudo-random number generator (PRNG), e.g., a drop rate or the shape of a damage distribution.

> The APIs are experimental, and may change without following SemVer.
> They summarize samples; they are not a statistical hypothesis testing tool.

`Experiment.Run` runs the trials, so the test method needs no loop.

### Experiment

`Experiment.Run<T>(Func<T> method, int trialCount)` calls `method` `trialCount` times and returns a sample space with `Samples`, `Min`, and `Max` (`T` must implement `IComparable`).

```csharp
[Test]
public void Roll_2D6_RangesFromTwoToTwelve()
{
    var sampleSpace = Experiment.Run(
        () => DiceGenerator.Roll(2, 6),
        1 << 20);

    Assert.That(sampleSpace.Max, Is.EqualTo(12), "max");
    Assert.That(sampleSpace.Min, Is.EqualTo(2), "min");
}
```

### DescriptiveStatistics

`DescriptiveStatistics<T>` calculates the frequency summary of a sample space.

- `Calculate(sampleSpace)` — calculate the summary
- `PeakFrequency`, `ValleyFrequency`, `MedianFrequency`, `MeanFrequency` — frequencies of the values
- `Bins` — the frequency of each bin; `new DescriptiveStatistics<T>(min, max, binSize)` sets the bins, while the default constructor bins each value
- `GetSummary()` — a summary string with an ASCII histogram; write it to the console with `Debug.Log` to read the distribution on failure

Assert a frequency with a tolerance (`Within`):

```csharp
[Test]
public void Roll_2D6_FrequenciesFollowTriangularDistribution()
{
    const int TrialCount = 1 << 20;
    const double Tolerance = TrialCount * 0.001d;
    var sampleSpace = Experiment.Run(
        () => DiceGenerator.Roll(2, 6),
        TrialCount);

    var statistics = new DescriptiveStatistics<int>();
    statistics.Calculate(sampleSpace);
    Debug.Log(statistics.GetSummary());

    Assert.That(statistics.PeakFrequency, Is.EqualTo(TrialCount / 6).Within(Tolerance), "peak");
    Assert.That(statistics.ValleyFrequency, Is.EqualTo(TrialCount / 36).Within(Tolerance), "valley");
}
```

### PixelPlot

`PixelPlot<T>` writes the samples as a pixel plot image, which shows a weak (short-period) PRNG as a visible pattern.
It accepts value-type samples only.

```csharp
var pixelPlot = new PixelPlot<float>();
pixelPlot.Plot(sampleSpace);
pixelPlot.WriteToFile();
```

`WriteToFile(directory, filename)` saves to `Application.persistentDataPath/TestHelper/Statistics/<TestContext.Test.Name>.png` by default; the command line argument `-testHelperStatisticsDirectory` also sets the directory.

---

## Runtime Utilities

### SceneManagerHelper

Load a scene by path (supports relative paths, works in Edit Mode, Play Mode, and on Player):

```csharp
await SceneManagerHelper.LoadSceneAsync("../../Scenes/SampleScene.unity");
```

Use with `[BuildScene]` if the scene is not in Build Settings.

### PathHelper

Create a unique temporary file path named after the running test:

```csharp
var path = PathHelper.CreateTemporaryFilePath(extension: "txt");
// → {Application.temporaryCachePath}/MyTestMethod.txt
```

Pass `namespaceToDirectory: true` to include namespace and class name in the path.
