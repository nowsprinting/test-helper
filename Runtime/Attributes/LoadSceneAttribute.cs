// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using NUnit.Framework.Interfaces;
using TestHelper.Attributes.Internals;
using TestHelper.RuntimeInternals;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TestHelper.Attributes
{
    /// <summary>
    /// Load a scene before running this test.
    /// </summary>
    /// <seealso cref="CreateSceneAttribute"/>
    /// <seealso cref="SceneManagerHelper"/>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class LoadSceneAttribute : BuildSceneAttribute, IOuterUnityTestAction
    {
        private readonly bool _destroyDontDestroyOnLoadObjects;
        private readonly bool _waitForShaderCompilation;

        /// <summary>
        /// Load a scene before running the test.
        /// <p/>
        /// This attribute has the following benefits:
        /// <list type="bullet">
        ///     <item>The same code can be used for Edit Mode tests and Play Mode tests in Editor and on Player.</item>
        ///     <item>Scene that are **NOT** in "Scenes in Build" can be specified.</item>
        ///     <item>The scene file path can be specified as a relative path from the test class file.</item>
        /// </list>
        /// </summary>
        /// <param name="path">Scene file path (optional).
        /// The path must start with `Assets/` or `Packages/` or `.`.
        /// And package name using `name` instead of `displayName`, when scene file is in the package
        /// (e.g., `Packages/com.nowsprinting.test-helper/Tests/Scenes/Scene.unity`).
        /// <p/>
        /// If the value is omitted, the scene name will be derived from the test file name
        /// (e.g., `Asset/Tests/ScreenshotTest.cs` will load `Asset/Tests/ScreenshotTest.unity`).
        /// </param>
        /// <param name="destroyDontDestroyOnLoadObjects">true: destroy the root GameObjects in the DontDestroyOnLoad scene (inactive ones too) before loading the scene, in Play Mode tests.
        /// The Unity Test Framework's runner and the GameObjects with <c>HideFlags.HideInHierarchy</c> are not destroyed.
        /// Does nothing in Edit Mode tests.
        /// The default will become <c>true</c> in a future release.
        /// </param>
        /// <param name="waitForShaderCompilation">true: after the scene is loaded, wait one frame and then wait until the asynchronous shader compilation completes (<c>ShaderUtil.anythingCompiling</c> becomes false), in Play Mode tests in the Editor.
        /// Use it to keep the placeholder the Editor renders while a shader is being compiled out of screenshots.
        /// Does nothing on the player and in Edit Mode tests.
        /// </param>
        /// <param name="callerFilePath">Test file path set by <see cref="CallerFilePathAttribute"/></param>
        /// <remarks>
        /// This process runs after <c>OneTimeSetUp</c> and before <c>SetUp</c>.
        /// If you want to load during <c>SetUp</c> and testing, use <see cref="BuildSceneAttribute"/> and <see cref="SceneManagerHelper.LoadSceneAsync"/> instead.
        /// <p/>
        /// For the process of including a Scene not in "Scenes in Build" to a build for player, see: <c>TestHelper.Editor.TemporaryBuildScenesUsingInTest</c>.
        /// </remarks>
        [SuppressMessage("ReSharper", "ExplicitCallerInfoArgument")]
        public LoadSceneAttribute(string path = null, bool destroyDontDestroyOnLoadObjects = false,
            bool waitForShaderCompilation = false, [CallerFilePath] string callerFilePath = null)
            : base(path, callerFilePath)
        {
            _destroyDontDestroyOnLoadObjects = destroyDontDestroyOnLoadObjects;
            _waitForShaderCompilation = waitForShaderCompilation;
        }

        /// <inheritdoc />
        public IEnumerator BeforeTest(ITest test)
        {
            if (_destroyDontDestroyOnLoadObjects)
            {
                yield return DontDestroyOnLoadObjects.DestroyAll();
            }

            // ReSharper disable once ExplicitCallerInfoArgument
            yield return SceneManagerHelper.LoadSceneAsync(ScenePath, LoadSceneMode.Single, LocalPhysicsMode.None,
                CallerFilePath);

            // Not inside the #if below: a field read only in the Editor raises CS0414 in player builds.
            if (!_waitForShaderCompilation || !Application.isPlaying)
            {
                yield break;
            }

#if UNITY_EDITOR
            // Not checking anythingCompiling right after the load: the Editor starts compiling a shader
            // when it is first rendered, so nothing is compiling until a frame is rendered.
            yield return null;

            while (UnityEditor.ShaderUtil.anythingCompiling)
            {
                yield return null;
            }
#endif
        }

        /// <inheritdoc />
        public IEnumerator AfterTest(ITest test)
        {
            yield return null;
        }
    }
}
