// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System.Collections;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using TestHelper.Attributes;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if ENABLE_FLIP_BINDING
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using TestHelper.Comparers;
#endif
#if ENABLE_UNITASK
using Cysharp.Threading.Tasks;
#endif

namespace TestHelper.RuntimeInternals
{
    [TestFixture]
    public class ScreenshotHelperTest
    {
        private const string TestScene = "../Scenes/ScreenshotTest.unity";
        private readonly string _defaultOutputDirectory = CommandLineArgs.GetScreenshotDirectory();

        private Text _text;

#if ENABLE_FLIP_BINDING
#if UNITY_EDITOR_LINUX
        // The built-in font falls back to a different OS font on Linux, so the macOS images exceed the FLIP tolerance
        private const string EditorImagesDirectory = "../Images/LinuxEditor/";
#else
        private const string EditorImagesDirectory = "../Images/OSXEditor/";
#endif

        [LoadAsset(EditorImagesDirectory + nameof(TakeScreenshot_ImagesMatch) + ".png")] // VGA
        private readonly Texture2D _expectedTakeScreenshotImagesMatch;
        // Note: In the image inspector window, set the following:
        //      - Advanced > Non-Power of 2: None
        //      - Advanced > Read/Write: on

#if UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
        [LoadAsset("../Images/OSXPlayer/" + nameof(TakeScreenshot_ImagesMatch) + ".png")] // VGA
#elif UNITY_ANDROID
        [LoadAsset("../Images/Android/Pixel6a/" + nameof(TakeScreenshot_ImagesMatch) + ".png")] // 1080x2400
#endif
        private readonly Texture2D _expectedTakeScreenshotImagesMatchOnPlayer;

        [LoadAsset(EditorImagesDirectory + nameof(TakeScreenshotAsync_ImagesMatch) + ".png")] // VGA
        private readonly Texture2D _expectedTakeScreenshotAsyncImagesMatch;

#if UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
        [LoadAsset("../Images/OSXPlayer/" + nameof(TakeScreenshotAsync_ImagesMatch) + ".png")] // VGA
#elif UNITY_ANDROID
        [LoadAsset("../Images/Android/Pixel6a/" + nameof(TakeScreenshotAsync_ImagesMatch) + ".png")] // 1080x2400
#endif
        private readonly Texture2D _expectedTakeScreenshotAsyncImagesMatchOnPlayer;

        [LoadAsset(EditorImagesDirectory + nameof(TakeScreenshotAsync_WithScale_ImagesMatch) + ".png")]
        private readonly Texture2D _expectedTakeScreenshotAsyncWithScaleImagesMatch;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            LoadAssetAttribute.LoadAssets(this);  // Must call this method to load assets.
            ConvertTexture2dFieldsToARGB32(this); // convert to same as actual texture format
        }
#endif

        [SetUp]
        public void SetUp()
        {
            // Reset the counter every attempt so a retry re-takes the screenshot under the base
            // name instead of drifting to `_2`, which this test's reconstructed base-name path can't find.
            PathHelper.ResetCounter();

            var textObject = GameObject.Find("Text");
            Assume.That(textObject, Is.Not.Null);

            _text = textObject.GetComponent<Text>();
            _text.text = TestContext.CurrentContext.Test.Name;
        }

        [UnityTest]
        [LoadScene(TestScene)]
        public IEnumerator TakeScreenshot_SaveToDefaultPath()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            yield return ScreenshotHelper.TakeScreenshot();

            Assert.That(path, Does.Exist.IgnoreDirectories);
#if !UNITY_ANDROID
            Assert.That(new FileInfo(path).Length, Is.GreaterThanOrEqualTo(0));
#endif
        }

#if ENABLE_FLIP_BINDING
        [UnityTest]
        [GameViewResolution(GameViewResolution.VGA)]
        [GizmosShowOnGameView(false)]
        [LoadScene(TestScene)]
        public IEnumerator TakeScreenshot_ImagesMatch()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            yield return ScreenshotHelper.TakeScreenshot();

            var expected = Application.isEditor
                ? _expectedTakeScreenshotImagesMatch
                : _expectedTakeScreenshotImagesMatchOnPlayer;
            var actual = LoadImage(path);

            var comparer = new FlipTexture2dEqualityComparer(meanErrorTolerance: 0.01f, peakErrorTolerance: 0.9f);
            Assert.That(actual, Is.EqualTo(expected).Using(comparer));
        }
#endif

        [UnityTest]
        [LoadScene(TestScene)]
        public IEnumerator TakeScreenshot_MultipleCall_SaveToEachFile()
        {
            var filename1 = $"{TestContext.CurrentContext.Test.Name}.png";
            var filename2 = $"{TestContext.CurrentContext.Test.Name}_1.png";

            var path1 = Path.Combine(_defaultOutputDirectory, filename1);
            if (File.Exists(path1))
            {
                File.Delete(path1);
            }

            var path2 = Path.Combine(_defaultOutputDirectory, filename2);
            if (File.Exists(path2))
            {
                File.Delete(path2);
            }

            _text.text = filename1;
            yield return ScreenshotHelper.TakeScreenshot(); // not specified

            _text.text = filename2;
            yield return ScreenshotHelper.TakeScreenshot(); // not specified

            // Verify after calling twice
            Assert.That(path1, Does.Exist.IgnoreDirectories);
            Assert.That(path2, Does.Exist.IgnoreDirectories);
        }

        [UnityTest]
        [LoadScene(TestScene)]
        public IEnumerator TakeScreenshot_SpecifySuperSizeAndStereoCaptureMode_NotWork()
        {
            yield return ScreenshotHelper.TakeScreenshot(
                superSize: 2,
                stereoCaptureMode: ScreenCapture.StereoScreenCaptureMode.BothEyes);
            LogAssert.Expect(LogType.Warning, "superSize and stereoCaptureMode cannot be specified at the same time.");
        }

        [UnityTest]
        [LoadScene(TestScene)]
        public IEnumerator TakeScreenshot_WithoutLogFilepath_SuppressLogging()
        {
            yield return ScreenshotHelper.TakeScreenshot(logFilepath: false);

            LogAssert.NoUnexpectedReceived(); // No output to Debug.Log
        }

#if ENABLE_UNITASK
        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshot_FromAsyncTest()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var coroutineRunner = new GameObject().AddComponent<CoroutineRunner>();
            await ScreenshotHelper.TakeScreenshot().ToUniTask(coroutineRunner);
            // Note: UniTask is required to be used from the async test.
            //   And also needs CoroutineRunner (any MonoBehaviour) because TakeScreenshot method uses WaitForEndOfFrame inside.
            //   See more information: https://github.com/Cysharp/UniTask#ienumeratortounitask-limitation

            Assert.That(path, Does.Exist.IgnoreDirectories);

            // tear down
            GameObject.Destroy(coroutineRunner);
        }

        private class CoroutineRunner : MonoBehaviour
        {
        }
#endif

#if UNITY_2023_1_OR_NEWER
        [Test]
        [GameViewResolution(GameViewResolution.VGA)]
        [UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.WindowsEditor, RuntimePlatform.LinuxEditor)]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsPngBytesAsync_ReturnsPngBytes()
        {
            var png = await ScreenshotHelper.TakeScreenshotAsPngBytesAsync();

            var texture = new Texture2D(0, 0);
            texture.LoadImage(png);

            Assert.That(texture.width, Is.EqualTo(640));
            Assert.That(texture.height, Is.EqualTo(480));
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_SaveToDefaultPath()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync();

            Assert.That(path, Does.Exist.IgnoreDirectories);
#if !UNITY_ANDROID
            Assert.That(new FileInfo(path).Length, Is.GreaterThanOrEqualTo(0));
#endif
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_WithJpegFormat_SaveToDefaultPath()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.jpeg");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync(format: ImageFormat.Jpeg);

            Assert.That(path, Does.Exist.IgnoreDirectories);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_ContinuousCall_SaveToEachFile()
        {
            var paths = new string[5];
            for (var i = 0; i < paths.Length; i++)
            {
                if (i == 0)
                {
                    paths[i] = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
                }
                else
                {
                    paths[i] = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}_{i}.png");
                }

                if (File.Exists(paths[i]))
                {
                    File.Delete(paths[i]);
                }
            }

            var tasks = new UniTask[paths.Length];
            for (var i = 0; i < paths.Length; i++)
            {
                _text.text = $"{TestContext.CurrentContext.Test.Name}_{i}";
                tasks[i] = ScreenshotHelper.TakeScreenshotAsync().AsUniTask();
                await UniTask.NextFrame();
            }

            await UniTask.WhenAll(tasks);

            foreach (var path in paths)
            {
                Assert.That(path, Does.Exist.IgnoreDirectories);
            }
        }

#if ENABLE_FLIP_BINDING
        [Test]
        [GameViewResolution(GameViewResolution.VGA)]
        [GizmosShowOnGameView(false)]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_ImagesMatch()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync();

            var expected = Application.isEditor
                ? _expectedTakeScreenshotAsyncImagesMatch
                : _expectedTakeScreenshotAsyncImagesMatchOnPlayer;
            var actual = LoadImage(path);

            var comparer = new FlipTexture2dEqualityComparer(meanErrorTolerance: 0.01f, peakErrorTolerance: 0.9f);
            Assert.That(actual, Is.EqualTo(expected).Using(comparer));
        }

        [Test]
        [GameViewResolution(GameViewResolution.VGA)]
        [UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.WindowsEditor, RuntimePlatform.LinuxEditor)]
        [GizmosShowOnGameView(false)]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_WithScale_ImagesMatch()
        {
            var path = Path.Combine(_defaultOutputDirectory, $"{TestContext.CurrentContext.Test.Name}.png");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync(scale: 0.5f);

            var expected = _expectedTakeScreenshotAsyncWithScaleImagesMatch;
            var actual = LoadImage(path);

            var comparer = new FlipTexture2dEqualityComparer(meanErrorTolerance: 0.01f, peakErrorTolerance: 0.9f);
            Assert.That(actual, Is.EqualTo(expected).Using(comparer));
        }
#endif

        [Test]
        [GameViewResolution(GameViewResolution.VGA)]
        [UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.WindowsEditor, RuntimePlatform.LinuxEditor)]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsJpegBytesAsync_ReturnsJpegBytes()
        {
            var jpeg = await ScreenshotHelper.TakeScreenshotAsJpegBytesAsync();

            var texture = new Texture2D(0, 0);
            texture.LoadImage(jpeg);

            Assert.That(texture.width, Is.EqualTo(640));
            Assert.That(texture.height, Is.EqualTo(480));
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_WithJpegFormat_SavesJpegFile([Values(1, 50, 100)] int quality)
        {
            var filename = $"TakeScreenshotAsync_WithJpegFormat_SavesJpegFile_quality{quality}";
            var path = Path.Combine(_defaultOutputDirectory, filename + ".jpeg");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync(
                directory: _defaultOutputDirectory,
                filename: filename,
                format: ImageFormat.Jpeg,
                quality: quality);

            Assert.That(path, Does.Exist.IgnoreDirectories);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_WithJpegFormatAndFilename_SavesWithJpegExtension()
        {
            var filename = "TakeScreenshotAsync_WithJpegFormatAndFilename_SavesWithJpegExtension";
            var path = Path.Combine(_defaultOutputDirectory, filename + ".jpeg");
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync(
                directory: _defaultOutputDirectory,
                filename: filename,
                format: ImageFormat.Jpeg);

            Assert.That(path, Does.Exist.IgnoreDirectories);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task TakeScreenshotAsync_WithJpegFormatAndJpegFilename_DoesNotDuplicateExtension()
        {
            var filename = "TakeScreenshotAsync_WithJpegFormatAndJpegFilename_DoesNotDuplicateExtension.jpeg";
            var path = Path.Combine(_defaultOutputDirectory, filename);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            await ScreenshotHelper.TakeScreenshotAsync(
                directory: _defaultOutputDirectory,
                filename: filename,
                format: ImageFormat.Jpeg);

            Assert.That(path, Does.Exist.IgnoreDirectories);
        }
#endif

#if ENABLE_FLIP_BINDING
        [SuppressMessage("ReSharper", "InconsistentNaming")]
        private static void ConvertTexture2dFieldsToARGB32(object testClassInstance)
        {
            var type = testClassInstance.GetType();
            var fields = type.GetFields(
                BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static);
            foreach (var field in fields)
            {
                if (field.FieldType == typeof(Texture2D))
                {
                    var src = (Texture2D)field.GetValue(testClassInstance);
                    if (src.format != TextureFormat.ARGB32)
                    {
                        var pixels = src.GetPixels32();
                        var dst = new Texture2D(src.width, src.height, TextureFormat.ARGB32, false);
                        dst.SetPixels32(pixels);
                        dst.Apply();
                        field.SetValue(testClassInstance, dst);
                    }
                }
            }
        }

        [SuppressMessage("ReSharper", "UnusedMember.Local")]
        private static Texture2D LoadExpectedImage()
        {
            var path = Path.Combine(
                "Packages/com.nowsprinting.test-helper/Tests/Images",
                $"{TestContext.CurrentContext.Test.Name}.png");
            return LoadImage(path);
        }

        private static Texture2D LoadImage(string path)
        {
            var bytes = File.ReadAllBytes(Path.GetFullPath(path));
            var texture = new Texture2D(0, 0);
            texture.LoadImage(bytes); // load png as ARGB32 format
            return texture;
        }
#endif
    }
}
