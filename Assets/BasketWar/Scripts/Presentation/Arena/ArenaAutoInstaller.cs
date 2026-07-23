using BasketWar.Bootstrap;
using BasketWar.Runtime.Basketball;
using BasketWar.Runtime.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BasketWar.Presentation.Arena
{
    /// <summary>
    /// Compatibility path for Arena scenes generated before the explicit presentation hook
    /// was added. The typed scene-generator hook remains the normal installation path.
    /// </summary>
    internal static class ArenaAutoInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ArenaSceneReferences references = Object.FindFirstObjectByType<ArenaSceneReferences>();
            if (references == null ||
                Object.FindFirstObjectByType<ArenaMatchCompositionRoot>() != null)
            {
                return;
            }

            BasketWarInputReader input = Object.FindFirstObjectByType<BasketWarInputReader>();
            GameObject hero = input != null ? input.gameObject : null;
            GameObject rootObject = new GameObject("[Arena Match Composition]");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            ArenaMatchCompositionRoot root = rootObject.AddComponent<ArenaMatchCompositionRoot>();
            root.Configure(
                references,
                input,
                hero != null ? hero.GetComponent<ShotMeterController>() : null,
                hero != null ? hero.GetComponent<BasketballShotController>() : null,
                hero != null ? hero.GetComponent<HeroModeController>() : null,
                hero != null ? hero.GetComponent<IsometricPlayerMotor>() : null);
        }
    }
}
