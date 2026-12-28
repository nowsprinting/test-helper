// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using TestHelper.Attributes.Internals;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace TestHelper.Attributes
{
    /// <summary>
    /// Create a new scene before running this test.
    /// </summary>
    /// <seealso cref="LoadSceneAttribute"/>
    [AttributeUsage(AttributeTargets.Method)]
    public class CreateSceneAttribute : NUnitAttribute, IOuterUnityTestAction
    {
        private readonly bool _camera;
        private readonly bool _light;
        private readonly bool _unloadOthers;
        private readonly bool _destroyDontDestroyOnLoadObjects;
        private Scene _beforeActiveScene;
        private Scene _newScene;

        /// <summary>
        /// Create a new scene before running the test.
        /// <p/>
        /// This attribute has the following benefits:
        /// <list type="bullet">
        ///     <item>Can be use same code for running Edit Mode tests, Play Mode tests in Editor, and on Player.</item>
        /// </list>
        /// </summary>
        /// <param name="camera">true: create main camera object (tagged <c>MainCamera</c>, so <c>Camera.main</c> returns it) in new scene</param>
        /// <param name="light">true: create directional light object in new scene</param>
        /// <param name="unloadOthers">true: unload other scenes before running the test</param>
        /// <param name="destroyDontDestroyOnLoadObjects">true: destroy the root GameObjects in the DontDestroyOnLoad scene (inactive ones too) before creating the scene, in Play Mode tests.
        /// The Unity Test Framework's runner and the GameObjects with <c>HideFlags.HideInHierarchy</c> are not destroyed.
        /// Does nothing in Edit Mode tests.
        /// The default will become <c>true</c> in a future release.
        /// </param>
        /// <remarks>
        /// This process runs after <c>OneTimeSetUp</c> and before <c>SetUp</c>.
        /// <p/>
        /// The created scene is unloaded after the test, even when the test fails.
        /// If no other scene is loaded, an empty scene is created before unloading it.
        /// In Edit Mode tests, the created scene remains while it is the active scene.
        /// </remarks>
        public CreateSceneAttribute(bool camera = false, bool light = false, bool unloadOthers = true,
            bool destroyDontDestroyOnLoadObjects = false)
        {
            _camera = camera;
            _light = light;
            _unloadOthers = unloadOthers;
            _destroyDontDestroyOnLoadObjects = destroyDontDestroyOnLoadObjects;
        }

        /// <inheritdoc />
        public IEnumerator BeforeTest(ITest test)
        {
            if (_destroyDontDestroyOnLoadObjects)
            {
                yield return DontDestroyOnLoadObjects.DestroyAll();
            }

            var newSceneName = $"Scene of {TestContext.CurrentContext.Test.FullName}";

            _beforeActiveScene = SceneManager.GetActiveScene();

            if (Application.isPlaying)
            {
                // Play Mode tests
                _newScene = SceneManager.CreateScene(newSceneName);
                SceneManager.SetActiveScene(_newScene);
            }
            else
            {
#if UNITY_EDITOR
                // Edit Mode tests
                _newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                _newScene.name = newSceneName;
#endif
            }

            if (_camera)
            {
                // The tag setter is banned to keep it out of the player loop; this runs once per test
                // in BeforeTest, and Camera.main resolves only MainCamera-tagged cameras, so the
                // assignment is unavoidable here.
#pragma warning disable RS0030 // Do not use banned APIs
                var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
#pragma warning restore RS0030
                camera.transform.position = new Vector3(0, 1, -10);
                camera.transform.LookAt(Vector3.zero);
            }

            if (_light)
            {
                var light = new GameObject("Directional Light").AddComponent<Light>();
                light.transform.position = new Vector3(0, 3, 0);
                light.transform.rotation = Quaternion.Euler(new Vector3(50, -30, 0));
                light.type = LightType.Directional;
                light.color = new Color(0xff, 0xf4, 0xd6);
            }

            if (_unloadOthers)
            {
                yield return UnloadOtherScenes();
            }
        }

        private IEnumerator UnloadOtherScenes()
        {
            var scenes = new List<Scene>();

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != _newScene && !scene.name.StartsWith("InitTestScene"))
                {
                    scenes.Add(scene);
                }
            }

            foreach (var scene in scenes)
            {
                var asyncOperation = SceneManager.UnloadSceneAsync(scene);
                while (asyncOperation != null && !asyncOperation.isDone)
                {
                    yield return null;
                }
            }
        }

        // Not SceneManager.sceneCount: it counts scenes still loading. Not loadedSceneCount: Unity 2019.4 lacks it.
        private bool IsAnotherSceneLoaded()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != _newScene && scene.isLoaded)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc />
        public IEnumerator AfterTest(ITest test)
        {
            if (!_newScene.isLoaded)
            {
                yield break;
            }

            if (_beforeActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(_beforeActiveScene);
            }

            // Edit Mode is left as is: its untitled scene does not block the next NewScene.
            if (!Application.isPlaying && SceneManager.GetActiveScene() == _newScene)
            {
                yield break;
            }

            // Unity cannot unload the last loaded scene, and leaving it loaded would keep its name taken on a retry.
            if (!IsAnotherSceneLoaded())
            {
                SceneManager.CreateScene($"Empty scene after {_newScene.name}");
            }

            yield return SceneManager.UnloadSceneAsync(_newScene);
        }
    }
}
