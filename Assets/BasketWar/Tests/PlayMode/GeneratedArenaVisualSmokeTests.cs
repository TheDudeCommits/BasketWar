using System.Collections;
using System.IO;
using BasketWar.Bootstrap;
using BasketWar.Presentation.Arena;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BasketWar.Tests.PlayMode
{
    public sealed class GeneratedArenaVisualSmokeTests
    {
        private bool _previousIgnoreFailingMessages;

        [SetUp]
        public void IgnoreEditorBridgeNoise()
        {
            // The optional Unity AI editor bridge can emit connection errors in batch mode.
            // This fixture verifies the rendered frame explicitly and restores the global
            // log policy after every test.
            _previousIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void RestoreLogAssertions()
        {
            LogAssert.ignoreFailingMessages = _previousIgnoreFailingMessages;
        }

        [UnityTest]
        [Category("RequiresGraphics")]
        public IEnumerator GeneratedArena_RendersAVisibleCourtAndRemainsStable()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Visual smoke capture requires a graphics device.");
            }

            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);

            ArenaMatchCompositionRoot root =
                Object.FindAnyObjectByType<ArenaMatchCompositionRoot>();
            Assert.That(root, Is.Not.Null);

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!root.IsReady && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(root.IsReady, Is.True);
            ArenaSceneReferences references =
                Object.FindAnyObjectByType<ArenaSceneReferences>();
            Assert.That(references, Is.Not.Null);
            Assert.That(references.GameplayCamera, Is.Not.Null);

            yield return new WaitForSeconds(0.25f);
            float openingCoverage = CaptureWorld(
                references.GameplayCamera,
                "ArenaVisualSmoke-Opening.png");
            Assert.That(
                openingCoverage,
                Is.GreaterThan(0.08f),
                "The opening gameplay frame must contain visible world geometry.");

            yield return new WaitForSeconds(4.75f);
            float stableCoverage = CaptureWorld(
                references.GameplayCamera,
                "ArenaVisualSmoke-Stable.png");
            Assert.That(
                root.LocalHealth.transform.position.y,
                Is.GreaterThan(-0.5f),
                "The local captain left the playable court during the visual smoke interval.");
            Assert.That(
                stableCoverage,
                Is.GreaterThan(0.08f),
                "The gameplay camera lost visible world geometry after five seconds.");
        }

        private static float CaptureWorld(Camera camera, string fileName)
        {
            const int width = 640;
            const int height = 360;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                frame.Apply(false, false);

                Color32[] pixels = frame.GetPixels32();
                int visiblePixels = 0;
                for (int index = 0; index < pixels.Length; index++)
                {
                    Color32 pixel = pixels[index];
                    if (pixel.r > 12 || pixel.g > 12 || pixel.b > 12)
                    {
                        visiblePixels++;
                    }
                }

                string projectRoot = Path.GetFullPath(
                    Path.Combine(Application.dataPath, ".."));
                string outputFolder =
                    Path.Combine(projectRoot, "Artifacts", "TestResults");
                Directory.CreateDirectory(outputFolder);
                File.WriteAllBytes(
                    Path.Combine(outputFolder, fileName),
                    frame.EncodeToPNG());

                return (float)visiblePixels / pixels.Length;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                Object.DestroyImmediate(frame);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
    }
}
