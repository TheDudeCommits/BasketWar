using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BasketWar.Bootstrap
{
    /// <summary>
    /// Owns the first scene transition and provides a stable future composition root for
    /// services that must survive scene changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneBootstrap : MonoBehaviour
    {
        [SerializeField] private string nextSceneName = "MainMenu";
        [SerializeField, Min(0f)] private float minimumDisplaySeconds = 0.2f;

        private static SceneBootstrap instance;
        private bool transitionStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            if (transitionStarted || instance != this)
            {
                yield break;
            }

            transitionStarted = true;

            if (minimumDisplaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(minimumDisplaySeconds);
            }
            else
            {
                yield return null;
            }

            if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                Debug.LogError(
                    $"BasketWar bootstrap cannot load scene '{nextSceneName}'. " +
                    "Regenerate the project scenes or add the scene to Build Settings.",
                    this);
                yield break;
            }

            yield return SceneManager.LoadSceneAsync(nextSceneName, LoadSceneMode.Single);
        }

        public void Configure(string sceneName, float displaySeconds)
        {
            nextSceneName = sceneName;
            minimumDisplaySeconds = Mathf.Max(0f, displaySeconds);
        }
    }
}
