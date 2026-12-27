// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: GLOSSARY.md

using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TestHelper.RuntimeInternals;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Is = TestHelper.Constraints.Is;

namespace TestHelper.Attributes
{
    [TestFixture]
    public class CreateSceneAttributeTest
    {
        [Test]
        [CreateScene]
        public void Attach_CreateNewSceneWithoutCameraAndLight()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Attributes.CreateSceneAttributeTest.Attach_CreateNewSceneWithoutCameraAndLight"));

            var rootGameObjects = scene.GetRootGameObjects(); // Note: GameObject.Find finds objects in inactive scenes
            Assert.That(rootGameObjects, Is.Empty);
        }

        [Test]
        [CreateScene(camera: true)]
        public void Attach_WithCamera_CreateNewSceneWithCamera()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Attributes.CreateSceneAttributeTest.Attach_WithCamera_CreateNewSceneWithCamera"));

            var rootGameObjects = scene.GetRootGameObjects(); // Note: GameObject.Find finds objects in inactive scenes
            Assert.That(rootGameObjects, Has.Length.EqualTo(1));
            Assert.That(rootGameObjects[0].name, Is.EqualTo("Main Camera"));
        }

        [Test]
        [Category("Acceptance")]
        [CreateScene(camera: true)]
        public void Attach_WithCamera_CameraMainIsCreatedCamera()
        {
            var mainCamera = Camera.main;
            Assert.That(mainCamera, Is.Not.Null);
            Assert.That(mainCamera.gameObject.name, Is.EqualTo("Main Camera"));
            Assert.That(SceneManager.GetActiveScene().GetRootGameObjects(), Has.Member(mainCamera.gameObject));
        }

        [Test]
        [CreateScene(light: true)]
        public void Attach_WithLight_CreateNewSceneWithLight()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Attributes.CreateSceneAttributeTest.Attach_WithLight_CreateNewSceneWithLight"));

            var rootGameObjects = scene.GetRootGameObjects(); // Note: GameObject.Find finds objects in inactive scenes
            Assert.That(rootGameObjects, Has.Length.EqualTo(1));
            Assert.That(rootGameObjects[0].name, Is.EqualTo("Directional Light"));
        }

        [Test]
        [CreateScene]
        public void AttachToParameterizedTest_CreateNewScene([Values(0, 1)] int i)
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                $"Scene of TestHelper.Attributes.CreateSceneAttributeTest.AttachToParameterizedTest_CreateNewScene({i})"));
        }

        [Test]
        [CreateScene]
        public async Task AttachToAsyncTest_CreateNewScene()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Attributes.CreateSceneAttributeTest.AttachToAsyncTest_CreateNewScene"));

            await Task.Yield();
        }

        [UnityTest]
        [CreateScene]
        // Not an async Task test: this test verifies the attribute on a coroutine-style UnityTest method;
        // the async Task variant is covered by the AttachToAsyncTest_ test.
#pragma warning disable UTF4006
        public IEnumerator AttachToUnityTest_CreateNewScene()
#pragma warning restore UTF4006
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Attributes.CreateSceneAttributeTest.AttachToUnityTest_CreateNewScene"));

            yield return null;
        }

        [UnityTest]
        [CreateScene]
        // Not an async Task test: awaiting AsyncOperation requires Unity 2023.1 or later,
        // but this package supports older versions.
#pragma warning disable UTF4006
        public IEnumerator UnloadCreatedSceneInTest_NoErrorInAfterTest()
#pragma warning restore UTF4006
        {
            var createdScene = SceneManager.GetActiveScene();

            var newScene = SceneManager.CreateScene("New Scene");
            SceneManager.SetActiveScene(newScene);

            yield return SceneManager.UnloadSceneAsync(createdScene);
        }

        [UnityTest]
        // Not an async Task test: this test yields the IEnumerators of BeforeTest and AfterTest the way Unity Test
        // Framework runs them, and awaiting an IEnumerator needs a library this package does not require.
#pragma warning disable UTF4006
        public IEnumerator AfterTest_PreviousActiveSceneUnloaded_UnloadsCreatedScene()
#pragma warning restore UTF4006
        {
            var previousScene = SceneManager.CreateScene("Previous Active Scene");
            SceneManager.SetActiveScene(previousScene);
            var createdSceneName = $"Scene of {TestContext.CurrentContext.Test.FullName}";
            var sut = new CreateSceneAttribute(unloadOthers: true);

            yield return sut.BeforeTest(null); // unloads the previous active scene
            yield return sut.AfterTest(null);

            Assert.That(SceneManager.GetSceneByName(createdSceneName).isLoaded, Is.False);
        }

        [UnityTest]
        [LoadScene("./LoadSceneAttributeTest.unity")] // Single mode, so no test runner's scene stays loaded
        // Not an async Task test: for the same reason as AfterTest_PreviousActiveSceneUnloaded_UnloadsCreatedScene.
#pragma warning disable UTF4006
        public IEnumerator AfterTest_CreatedSceneIsOnlyLoadedScene_UnloadsCreatedScene()
#pragma warning restore UTF4006
        {
            var createdSceneName = $"Scene of {TestContext.CurrentContext.Test.FullName}";
            var sut = new CreateSceneAttribute(unloadOthers: true);

            yield return sut.BeforeTest(null); // unloads the loaded scene
            yield return sut.AfterTest(null);

            Assert.That(SceneManager.GetSceneByName(createdSceneName).isLoaded, Is.False);
        }

        [UnityTest]
        [LoadScene("./LoadSceneAttributeTest.unity")] // Single mode, so no test runner's scene stays loaded
        // Not an async Task test: for the same reason as AfterTest_PreviousActiveSceneUnloaded_UnloadsCreatedScene.
#pragma warning disable UTF4006
        public IEnumerator AfterTest_AnotherSceneIsStillLoading_UnloadsCreatedScene()
#pragma warning restore UTF4006
        {
            var createdSceneName = $"Scene of {TestContext.CurrentContext.Test.FullName}";
            var sut = new CreateSceneAttribute(unloadOthers: true);
            yield return sut.BeforeTest(null); // unloads the loaded scene
            var loading = SceneManagerHelper.LoadSceneAsync("./LoadSceneAttributeTest.unity", LoadSceneMode.Additive);
            Assume.That(SceneManager.sceneCount, Is.EqualTo(2));

            yield return sut.AfterTest(null);
            yield return loading;

            Assert.That(SceneManager.GetSceneByName(createdSceneName).isLoaded, Is.False);
        }

        [TestFixture]
        public class UnloadOthersOptionTest
        {
            private const string TestSceneName = "UnloadOthersOptionTestScene";

            [Test]
            [Order(0)]
            public void UnloadOthersOption_BeforeTest()
            {
                SceneManager.CreateScene(TestSceneName); // create dummy scene, not activate.
            }

            [Test]
            [Order(1)]
            [CreateScene(unloadOthers: false)]
            public void UnloadOthersOption_False_NotUnloadOtherScenes()
            {
                var scene = SceneManager.GetSceneByName(TestSceneName);
                Assert.That(scene.isLoaded, Is.True);
            }

            [Test]
            [Order(2)]
            [CreateScene(unloadOthers: true)]
            public void UnloadOthersOption_True_UnloadOtherScenes()
            {
                var scene = SceneManager.GetSceneByName(TestSceneName);
                Assert.That(scene.isLoaded, Is.False);
            }
        }

        [TestFixture]
        public class DestroyDontDestroyOnLoadObjectsOptionTest
        {
            private static readonly Dictionary<string, CreateSceneAttribute> s_sutsNotDestroying =
                new Dictionary<string, CreateSceneAttribute>
                {
                    { "omitted", new CreateSceneAttribute() },
                    { "false", new CreateSceneAttribute(destroyDontDestroyOnLoadObjects: false) },
                };

            private GameObject _dontDestroyOnLoadObject;

            private GameObject CreateDontDestroyOnLoadObject()
            {
                _dontDestroyOnLoadObject = new GameObject("Singleton");
                Object.DontDestroyOnLoad(_dontDestroyOnLoadObject);
                return _dontDestroyOnLoadObject;
            }

            [TearDown]
            public void TearDown()
            {
                // Not left to the next scene load: a DontDestroyOnLoad object outlives it.
                Object.DestroyImmediate(_dontDestroyOnLoadObject);
            }

            // Not async Task tests: these tests yield the IEnumerator of BeforeTest and AfterTest the way
            // Unity Test Framework runs it, and awaiting an IEnumerator needs a library this package does not require.
#pragma warning disable UTF4006
            [UnityTest]
            [Category("Acceptance")]
            public IEnumerator
                BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInPlayMode_DestroysDontDestroyOnLoadObject(
                    [Values] bool unloadOthers)
            {
                var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
                var sut = new CreateSceneAttribute(unloadOthers: unloadOthers, destroyDontDestroyOnLoadObjects: true);

                yield return sut.BeforeTest(null);

                Assert.That(dontDestroyOnLoadObject, Is.Destroyed);
                yield return sut.AfterTest(null);
            }

            [UnityTest]
            public IEnumerator
                BeforeTest_DestroyDontDestroyOnLoadObjectsIsFalseInPlayMode_DoesNotDestroyDontDestroyOnLoadObject(
                    [Values("omitted", "false")] string destroyDontDestroyOnLoadObjects)
            {
                var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();
                var sut = s_sutsNotDestroying[destroyDontDestroyOnLoadObjects];

                yield return sut.BeforeTest(null);

                Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
                yield return sut.AfterTest(null);
            }

            [UnityTest]
            [Category("Acceptance")]
            public IEnumerator AfterTest_DontDestroyOnLoadObjectExists_DoesNotDestroyDontDestroyOnLoadObject(
                [Values] bool destroyDontDestroyOnLoadObjects)
            {
                var sut = new CreateSceneAttribute(destroyDontDestroyOnLoadObjects: destroyDontDestroyOnLoadObjects);
                yield return sut.BeforeTest(null);
                var dontDestroyOnLoadObject = CreateDontDestroyOnLoadObject();

                yield return sut.AfterTest(null);

                Assert.That(dontDestroyOnLoadObject, Is.Not.Destroyed);
            }
#pragma warning restore UTF4006
        }
    }
}
