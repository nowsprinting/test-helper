// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: GLOSSARY.md
// Test-basis: https://docs.unity3d.com/2019.4/Documentation/Manual/AsynchronousShaderCompilation.html

using System.Collections;
using NUnit.Framework;
using TestHelper.Attributes;
using UnityEngine;
using UnityEngine.TestTools;

namespace TestHelper.Editor.Attributes
{
    [TestFixture]
    public class LoadSceneAttributeTest
    {
        private const string TestScene = "Packages/com.nowsprinting.test-helper/Tests/Scenes/NotInScenesInBuild.unity";
        private const string ObjectName = "CubeInNotInScenesInBuild";

        [Test]
        [LoadScene(TestScene)]
        public void Attach_LoadedSceneNotInBuild()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);
        }

        [Test]
        [Category("Acceptance")]
        [LoadScene(TestScene, destroyDontDestroyOnLoadObjects: true)]
        public void BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInEditMode_LoadsScene()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);
        }

        [Test]
        [Category("Acceptance")]
        [LoadScene(TestScene, waitForShaderCompilation: true)]
        public void BeforeTest_WaitForShaderCompilationIsTrueInEditMode_LoadsScene()
        {
            var cube = GameObject.Find(ObjectName);
            Assert.That(cube, Is.Not.Null);
        }

        [UnityTest]
        [Category("Acceptance")]
        // Not an async Task test: this test yields the IEnumerator of BeforeTest the way Unity Test Framework
        // runs it. Not the attribute attached: a log output before the test body is outside what LogAssert checks.
#pragma warning disable UTF4006
        public IEnumerator BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInEditMode_OutputsNoLog()
#pragma warning restore UTF4006
        {
            var sut = new LoadSceneAttribute(TestScene, destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            LogAssert.NoUnexpectedReceived();
        }
    }
}
