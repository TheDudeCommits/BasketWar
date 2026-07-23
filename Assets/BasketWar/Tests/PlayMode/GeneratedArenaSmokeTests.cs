using System.Collections;
using BasketWar.Bootstrap;
using BasketWar.Core;
using BasketWar.Presentation.Arena;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BasketWar.Tests.PlayMode
{
    public sealed class GeneratedArenaSmokeTests
    {
        [UnityTest]
        public IEnumerator GeneratedArena_ComposesAPlayableLocalMatch()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);

            ArenaMatchCompositionRoot root =
                Object.FindFirstObjectByType<ArenaMatchCompositionRoot>();
            Assert.That(root, Is.Not.Null, "Arena composition root was not generated.");

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!root.IsReady && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(root.IsReady, Is.True, "Arena composition did not become ready.");
            Assert.That(root.Match, Is.Not.Null);
            Assert.That(root.Match.Phase, Is.EqualTo(MatchPhase.Playing));
            Assert.That(root.LocalHealth, Is.Not.Null);
            Assert.That(root.RivalHealth, Is.Not.Null);
            Assert.That(root.LocalHealth.CurrentHealth, Is.EqualTo(MatchRules.StartingHeroHealth));
            Assert.That(root.RivalHealth.CurrentHealth, Is.EqualTo(MatchRules.StartingHeroHealth));
            Assert.That(root.LocalCardShop, Is.Not.Null);
            Assert.That(root.LocalCardShop.Hand.Count, Is.EqualTo(MatchRules.StartingHandSize));
            Assert.That(root.RivalAI, Is.Not.Null);
            Assert.That(root.LocalInput, Is.Not.Null);
            Assert.That(root.LocalInput.GameplayInputEnabled, Is.True);

            ArenaSceneReferences references =
                Object.FindFirstObjectByType<ArenaSceneReferences>();
            Assert.That(references, Is.Not.Null);
            Assert.That(references.GameplayCamera, Is.Not.Null);
            Assert.That(references.Hoops.Count, Is.EqualTo(2));
            Assert.That(references.HeroSpawns.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(references.SoftLaneCenters.Count, Is.EqualTo(3));

            GameObject environment = GameObject.Find("[Environment]");
            Assert.That(environment, Is.Not.Null);
            Assert.That(environment.activeInHierarchy, Is.True);
            Renderer[] environmentRenderers =
                environment.GetComponentsInChildren<Renderer>(false);
            Assert.That(environmentRenderers.Length, Is.GreaterThan(40));

            Camera gameplayCamera = references.GameplayCamera;
            Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(gameplayCamera);
            int renderersInsideFrustum = 0;
            for (int index = 0; index < environmentRenderers.Length; index++)
            {
                if (GeometryUtility.TestPlanesAABB(
                        frustumPlanes,
                        environmentRenderers[index].bounds))
                {
                    renderersInsideFrustum++;
                }
            }

            Assert.That(
                renderersInsideFrustum,
                Is.GreaterThan(10),
                "Generated court geometry must intersect the opening camera frustum.");

            CardArtLibrary cardArt =
                Resources.Load<CardArtLibrary>("Generated/BasketWarCardArtLibrary");
            Assert.That(cardArt, Is.Not.Null);
            Assert.That(cardArt.Entries.Count, Is.EqualTo(41));

            Assert.That(root.LocalShotMeter, Is.Not.Null);
            Assert.That(root.LocalShotMeter.TryBeginCharge(), Is.True);
            yield return null;
            Assert.That(root.LocalShotMeter.IsCharging, Is.True);
            Assert.That(root.LocalShotMeter.CancelCharge(), Is.True);

            float startingHeroHeight = root.LocalHealth.transform.position.y;
            yield return new WaitForSeconds(1f);
            Assert.That(
                root.LocalHealth.transform.position.y,
                Is.GreaterThan(-0.5f),
                "The local captain must remain supported by the generated court collider.");
            Assert.That(
                Mathf.Abs(root.LocalHealth.transform.position.y - startingHeroHeight),
                Is.LessThan(0.5f));

            Rigidbody localBody = root.LocalHealth.GetComponent<Rigidbody>();
            Assert.That(localBody, Is.Not.Null);
            localBody.position = new Vector3(50f, startingHeroHeight, -50f);
            yield return new WaitForFixedUpdate();
            Assert.That(Mathf.Abs(localBody.position.x), Is.LessThanOrEqualTo(13.11f));
            Assert.That(Mathf.Abs(localBody.position.z), Is.LessThanOrEqualTo(6.61f));

            localBody.position = new Vector3(0f, -8f, 0f);
            localBody.linearVelocity = Vector3.down * 20f;
            yield return new WaitForFixedUpdate();
            Assert.That(localBody.position.y, Is.GreaterThan(-0.5f));
            Assert.That(Mathf.Abs(localBody.linearVelocity.x), Is.LessThan(0.01f));
            Assert.That(Mathf.Abs(localBody.linearVelocity.z), Is.LessThan(0.01f));
            Assert.That(
                Mathf.Abs(localBody.linearVelocity.y),
                Is.LessThan(1f),
                "Recovery must clear the forced fall velocity while allowing normal gravity.");
        }
    }
}
