// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: GLOSSARY.md

using System.Collections;
using NUnit.Framework;
using TestHelper.Attributes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TestHelper.Editor.Attributes
{
    [TestFixture]
    public class CreateSceneAttributeTest
    {
        [Test]
        [CreateScene(camera: true, light: true)]
        public void Attach_CreateNewSceneWithCameraAndLight()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Editor.Attributes.CreateSceneAttributeTest.Attach_CreateNewSceneWithCameraAndLight"));

            var camera = GameObject.Find("Main Camera");
            Assert.That(camera, Is.Not.Null);

            var light = GameObject.Find("Directional Light");
            Assert.That(light, Is.Not.Null);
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

        [UnityTest]
        [Category("Acceptance")]
        // Not an async Task test: this test yields the IEnumerator of BeforeTest the way Unity Test Framework
        // runs it. Not the attribute attached: a log output before the test body is outside what LogAssert checks.
#pragma warning disable UTF4006
        public IEnumerator BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInEditMode_OutputsNoLogAndThrowsNoException()
#pragma warning restore UTF4006
        {
            var sut = new CreateSceneAttribute(destroyDontDestroyOnLoadObjects: true);

            yield return sut.BeforeTest(null);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        [Category("Acceptance")]
        [CreateScene(destroyDontDestroyOnLoadObjects: true)]
        public void BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInEditMode_CreatesNewScene()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(
                "Scene of TestHelper.Editor.Attributes.CreateSceneAttributeTest.BeforeTest_DestroyDontDestroyOnLoadObjectsIsTrueInEditMode_CreatesNewScene"));
        }
    }
}
