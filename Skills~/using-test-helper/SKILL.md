---
name: using-test-helper
description: >-
  Reverse lookup of the Test Helper package (com.nowsprinting.test-helper) APIs for Unity Test Framework: which attribute, constraint, or comparer fits what a test needs.
  Make sure to use this skill whenever writing, creating, editing, or modifying test code files (files under Tests/), even for a one-line fix, so that a Test Helper API is used wherever one fits instead of hand-written setup or assertions.
  Covers scene setup for any test that creates a GameObject or opens a scene (CreateScene, LoadScene), screenshots (TakeScreenshot), faster animation waits (TimeScale), UI layout assertions (WithinScreen, WithinContainer, Overlapping, and TextOverflowing constraints), image comparison (FlipTexture2dEqualityComparer), and verification of random behavior such as a drop rate (Statistics APIs).
user-invocable: false
license: MIT
compatibility: Designed for coding agents working in a Unity project that has the com.nowsprinting.test-helper package installed.
metadata:
  author: Koji Hasegawa
---

Reverse lookup of the Test Helper package (`com.nowsprinting.test-helper`) APIs: finds the API by what a test needs, and points to the reference section that holds its usage.

Out of scope:

- Finding and operating UI GameObjects — the [test-helper.ui](https://github.com/nowsprinting/test-helper.ui) package
- Replacing `UnityEngine.Random` with a test double — the [test-helper.random](https://github.com/nowsprinting/test-helper.random) package

## Instructions

1. Before writing or modifying a test, find every row of [Reverse Lookup](#reverse-lookup) that matches the test.
2. Read the reference section each matching row points to before using its API: the section holds the required assembly references and `using` directives, and the pitfalls that compile and still fail, e.g., the declaration order of `[TakeScreenshot]` and `[CreateScene]`.
3. Use the API instead of hand-written code that serves the same purpose.

## Reverse Lookup

The Section column names a section of [references/test-helper.md](references/test-helper.md).

### Arrange the test environment

| When the test …                                              | Use                                                                           | Section                          |
|--------------------------------------------------------------|-------------------------------------------------------------------------------|----------------------------------|
| creates a `GameObject` or instantiates a prefab              | `[CreateScene]`                                                               | Scene setup                      |
| runs against an existing scene                               | `[LoadScene]`                                                                 | Scene setup                      |
| loads a scene partway through the test                       | `SceneManagerHelper.LoadSceneAsync`                                           | Scene setup, SceneManagerHelper  |
| runs on a player with a scene that is not in Build Settings  | `[BuildScene]`                                                                | Scene setup                      |
| needs an asset, e.g., a prefab, in a field                   | `[LoadAsset]`                                                                 | Asset loading                    |
| needs the Game View focused                                  | `[FocusGameView]`                                                             | Game View                        |
| has an expected result that depends on the screen resolution | `[GameViewResolution]`                                                        | Game View, Screenshots and video |
| must run at a fixed resolution in CI                         | `-testHelperGameViewResolution` and the other resolution command line options | Game View                        |
| needs Gizmos shown or hidden in the Game View                | `[GizmosShowOnGameView]`                                                      | Game View                        |
| waits for animations to finish                               | `[TimeScale]`                                                                 | Timing                           |
| writes a temporary file                                      | `PathHelper.CreateTemporaryFilePath`                                          | PathHelper                       |

### Skip a test where it cannot run

| When the test …                     | Use                  | Section         |
|-------------------------------------|----------------------|-----------------|
| cannot run in `-batchmode`          | `[IgnoreBatchMode]`  | Skip conditions |
| cannot run in Editor window mode    | `[IgnoreWindowMode]` | Skip conditions |
| applies only to some Unity versions | `[UnityVersion]`     | Skip conditions |

### Capture what the test rendered

| When the test …                                                                   | Use                                    | Section               |
|-----------------------------------------------------------------------------------|----------------------------------------|-----------------------|
| is verified by looking at the rendered screen after it completes                  | `[TakeScreenshot]`                     | Screenshots and video |
| needs a screenshot at a specific point, or before `TearDown` destroys the objects | `ScreenshotHelper.TakeScreenshotAsync` | Screenshots and video |
| needs a video of the test run                                                     | `[RecordVideo]`                        | Screenshots and video |

### Assert the expected result

| When the test expects …                                                               | Use                             | Section            |
|---------------------------------------------------------------------------------------|---------------------------------|--------------------|
| a `UnityEngine.Object` to be destroyed, or not destroyed                              | `Is.Destroyed`                  | Constraints        |
| a dialog, popup, or other top-level panel to stay within the screen                   | `Is.WithinScreen`               | Layout constraints |
| an element to stay within its parent container, or not to be clipped by `RectMask2D`  | `Is.WithinContainer`            | Layout constraints |
| UI elements not to overlap each other                                                 | `Is.Not.Overlapping`            | Layout constraints |
| text not to overflow its own `RectTransform`                                          | `Is.Not.TextOverflowing`        | Layout constraints |
| a `Texture2D` to match an expected image perceptually                                 | `FlipTexture2dEqualityComparer` | Comparers          |
| two XML strings to be equivalent regardless of element order, comments, or whitespace | `XmlComparer`                   | Comparers          |

### Verify random behavior

| When the test expects …                                                           | Use                                          | Section               |
|-----------------------------------------------------------------------------------|----------------------------------------------|-----------------------|
| the minimum and maximum of the values a randomized SUT returns, e.g., a dice roll | `Experiment.Run`                             | Experiment            |
| a rate or the shape of a distribution, e.g., a drop rate                          | `Experiment.Run` and `DescriptiveStatistics` | DescriptiveStatistics |
| a weak (short-period) pseudo-random number generator to show as a visible pattern | `PixelPlot`                                  | PixelPlot             |
