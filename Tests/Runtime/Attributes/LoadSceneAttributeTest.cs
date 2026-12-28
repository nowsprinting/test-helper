// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: GLOSSARY.md
// Test-basis: https://docs.unity3d.com/2019.4/Documentation/Manual/AsynchronousShaderCompilation.html

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using TestHelper.Constraints;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using Is = TestHelper.Constraints.Is;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TestHelper.Attributes
{
    [TestFixture]
    public class LoadSceneAttributeTest
    {
        private const string TestScene = "Packages/com.nowsprinting.test-helper/Tests/Scenes/NotInScenesInBuild.unity";
        private const string SingleColorScene = "Packages/com.nowsprinting.test-helper/Tests/Scenes/SingleColor.unity";

        private const string SingleColorShader =
            "Packages/com.nowsprinting.test-helper/Tests/Scenes/SingleColor.shader";

        private const string ObjectName = "CubeInNotInScenesInBuild";
        private const string RunnerName = "Code-based tests runner";

        private static readonly Dictionary<string, (string name, HideFlags hideFlags, int count)> s_rulesDestroying =
            new Dictionary<string, (string name, HideFlags hideFlags, int count)>
            {
                { "Singleton", ("Singleton", HideFlags.None, 1) },
                { "Code-based tests runner (1)", ("Code-based tests runner (1)", HideFlags.None, 1) },
                { "My Code-based tests runner", ("My Code-based tests runner", HideFlags.None, 1) },
                { "Singleton with HideInInspector", ("Singleton", HideFlags.HideInInspector, 1) },
                { "3 Singletons", ("Singleton", HideFlags.None, 3) },
            };

        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        private GameObject CreateDontDestroyOnLoadObject(string name = "Singleton",
            HideFlags hideFlags = HideFlags.None)
        {
            var gameObject = new GameObject(name) { hideFlags = hideFlags };
            Object.DontDestroyOnLoad(gameObject);
            _createdObjects.Add(gameObject);
            return gameObject;
        }

        [TearDown]
        public void TearDown()
        {
            // Not left to the next scene load: DontDestroyOnLoad objects outlive it, and a cube left over
            // gives false negatives in subsequent tests.
            _createdObjects.ForEach(Object.DestroyImmediate);
            _createdObjects.Clear();
            Object.DestroyImmediate(GameObject.Find(ObjectName));
        }

        [Test]
        [LoadScene(TestScene)]
        public void Attach_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task AttachToAsyncTest_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
            await Task.Yield();
        }

        [UnityTest]
        [LoadScene(TestScene)]
        // Not an async Task test: this test verifies the attribute on a coroutine-style UnityTest method;
        // the async Task variant is covered by the AttachToAsyncTest_ test.
#pragma warning disable UTF4006
        public IEnumerator AttachToUnityTest_LoadedSceneNotInBuild()
#pragma warning restore UTF4006
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
            yield return null;
        }

        [Test]
        [LoadScene("Packages/com.nowsprinting.test-helper/**/NotInScenesInBuildForGlob.unity")]
        public void UsingGlob_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
        }

        [Test]
        [LoadScene("../../Scenes/NotInScenesInBuildForRelative.unity")]
        public void UsingRelativePath_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
        }

        [Test]
        [LoadScene]
        public void UsingInferredPath_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);

            Object.Destroy(cube); // For not giving false negatives in subsequent tests.
        }

        // Not async Task tests: these tests yield the IEnumerator of BeforeTest and AfterTest the way
        // Unity Test Framework runs it, and awaiting an IEnumerator needs a library this package does not require.
#pragma warning disable UTF4006
        [UnityTest]
        public IEnumerator BeforeTest_DestroyDontDestroyOnLoadObjectsIsFalse_DoesNotDestroyDontDestroyOnLoadObject()
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: false);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
        }

        [UnityTest]
        public IEnumerator BeforeTest_DestroyDontDestroyOnLoadObjectsIsOmitted_DoesNotDestroyDontDestroyOnLoadObject()
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
            var sut = new LoadSceneAttribute(TestScene);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator
            BeforeTest_DontDestroyOnLoadObjectNamedCodeBasedTestsRunner_DoesNotDestroyDontDestroyOnLoadObject()
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject(RunnerName);
            dontDestroyOnLoadObject.SetActive(false); // Unity Test Framework finds its runner by name among active ones
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator BeforeTest_DontDestroyOnLoadObjectWithHideInHierarchy_DoesNotDestroyDontDestroyOnLoadObject(
            [Values(HideFlags.HideInHierarchy, HideFlags.HideInHierarchy | HideFlags.HideInInspector)]
            HideFlags hideFlags)
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject(hideFlags: hideFlags);
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
        }

        // Not [TestCase] nor [Sequential]: neither runs on a coroutine-style UnityTest method, so the parameter
        // names a rule of the table below.
        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrue_DestroysDontDestroyOnLoadObjects(
            [Values("Singleton", "Code-based tests runner (1)", "My Code-based tests runner",
                "Singleton with HideInInspector", "3 Singletons")]
            string rule)
        {
            var (name, hideFlags, count) = s_rulesDestroying[rule];
            var dontDestroyOnLoadObjects = Enumerable.Range(0, count)
                .Select(_ => CreateDontDestroyOnLoadObject(name, hideFlags))
                .ToArray();
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObjects, Has.All.Destroyed());
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator BeforeTest_DontDestroyOnLoadObjectHasDescendants_DestroysDescendants()
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
            var child = new GameObject("Child");
            child.transform.SetParent(dontDestroyOnLoadObject.transform);
            var grandchild = new GameObject("Grandchild");
            grandchild.transform.SetParent(child.transform);
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(child, Is.Destroyed, "child");
            Assert.That(grandchild, Is.Destroyed, "grandchild");
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator BeforeTest_DontDestroyOnLoadObjectIsInactive_DestroysDontDestroyOnLoadObject()
        {
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
            dontDestroyOnLoadObject.SetActive(false);
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Destroyed);
        }

        [UnityTest]
        public IEnumerator BeforeTest_NoDontDestroyOnLoadObjects_LoadsScene()
        {
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(GameObject.Find(ObjectName), Is.Not.Null);
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator BeforeTest_DontSaveObjectOutsideDontDestroyOnLoadScene_DoesNotDestroyObject()
        {
            var runner = GameObject.Find(RunnerName);
            Assume.That(runner, Is.Not.Null);
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            Assert.That(runner, Is.Not.Destroyed);
        }

        [UnityTest]
        [Category("Acceptance")]
        public IEnumerator AfterTest_DontDestroyOnLoadObjectExists_DoesNotDestroyDontDestroyOnLoadObject(
            [Values] bool destroyDontDestroyOnLoadObjects)
        {
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects);
            yield return sut.BeforeTest(null);
            var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();

            yield return sut.AfterTest(null);

            Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
        }

#if UNITY_EDITOR
        // Not compiled for the player: the shader has no placeholder to wait out there, and making it
        // uncompiled needs UnityEditor.ShaderUtil.
        [UnityTest]
        [Category("Acceptance")]
        [FocusGameView]
        [IgnoreBatchMode("WaitForEndOfFrame is not evoked in batchmode.")]
        public IEnumerator
            BeforeTest_WaitForShaderCompilationIsTrueAndSceneHasUncompiledShader_WaitsForShaderCompilation()
        {
            Assume.That(EditorSettings.asyncShaderCompilation, Is.True);
            // Not ShaderUtil.ClearCachedData nor a forced reimport: the shader stays compiled after both.
            // A function under a unique name changes the source, so no compiled variant of it exists.
            var uniqueSource = File.ReadAllText(SingleColorShader)
                .Replace("ENDCG", $"float Unused{Guid.NewGuid():N}() {{ return 0; }}\nENDCG");
            ShaderUtil.UpdateShaderAsset(AssetDatabase.LoadAssetAtPath<Shader>(SingleColorShader), uniqueSource);
            var sut = new LoadSceneAttribute(SingleColorScene, waitForShaderCompilation: true);

            yield return sut.BeforeTest(null);

            yield return new WaitForEndOfFrame();
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            var actual = screen.GetPixel(screen.width / 2, screen.height / 2);
            Object.Destroy(screen);
            Assert.That(actual, Is.EqualTo(Color.red).Using(new ColorEqualityComparer(0.1f)));
        }
#endif

        [UnityTest]
        public IEnumerator BeforeTest_WaitForShaderCompilationIsFalse_DoesNotWaitForShaderCompilation()
        {
            var sut = new LoadSceneAttribute(TestScene, waitForShaderCompilation: false);
            var sceneLoadedFrame = -1;
            UnityAction<Scene, LoadSceneMode> recordFrame = (_, __) => sceneLoadedFrame = Time.frameCount;
            SceneManager.sceneLoaded += recordFrame;

            yield return sut.BeforeTest(null);
            var actual = Time.frameCount;

            SceneManager.sceneLoaded -= recordFrame;
            Assert.That(actual, Is.EqualTo(sceneLoadedFrame));
        }

        [UnityTest]
        public IEnumerator BeforeTest_WaitForShaderCompilationIsOmitted_DoesNotWaitForShaderCompilation()
        {
            var sut = new LoadSceneAttribute(TestScene);
            var sceneLoadedFrame = -1;
            UnityAction<Scene, LoadSceneMode> recordFrame = (_, __) => sceneLoadedFrame = Time.frameCount;
            SceneManager.sceneLoaded += recordFrame;

            yield return sut.BeforeTest(null);
            var actual = Time.frameCount;

            SceneManager.sceneLoaded -= recordFrame;
            Assert.That(actual, Is.EqualTo(sceneLoadedFrame));
        }
#pragma warning restore UTF4006
    }
}
