using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BaskgayBall.UI
{
    public class LoadingScreen : MonoBehaviour
    {
        [Header("Duration & Transition")]
        [Tooltip("Tiempo minimo en segundos que permanecera visible la pantalla de carga.")]
        [SerializeField] private float minDuration = 2.0f;

        [Tooltip("Duracion del desvanecimiento (fade out) en segundos.")]
        [SerializeField] private float fadeOutDuration = 0.5f;

        [Tooltip("Si esta activo, solo se mostrara una vez al arrancar el juego (no al volver de una partida).")]
        [SerializeField] private bool onlyOnStartup = true;

        [Header("Scene Loading Mode")]
        [Tooltip("Si esta activo, carga asincronamente la escena especificada en 'targetSceneName'. Si esta desactivado, funciona como overlay que hace fade out.")]
        [SerializeField] private bool loadNextScene = false;

        [Tooltip("Nombre de la escena a cargar si loadNextScene es true.")]
        [SerializeField] private string targetSceneName = "MainMenu";

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image titleImage;
        [SerializeField] private TextMeshProUGUI loadingText;

        [Header("Text Animation")]
        [SerializeField] private string baseText = "Loading";
        [SerializeField] private float dotInterval = 0.35f;
        [SerializeField] private int maxDots = 3;

        private static bool _hasShownStartupLoading = false;
        private Coroutine _textRoutine;
        private Coroutine _flowRoutine;

        public static bool HasShownStartupLoading => _hasShownStartupLoading;

        private void Awake()
        {
            if (onlyOnStartup && _hasShownStartupLoading)
            {
                gameObject.SetActive(false);
                return;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        private void Start()
        {
            if (onlyOnStartup && _hasShownStartupLoading)
            {
                return;
            }

            _hasShownStartupLoading = true;

            if (loadingText != null)
            {
                _textRoutine = StartCoroutine(AnimateLoadingTextRoutine());
            }

            _flowRoutine = StartCoroutine(LoadingFlowRoutine());
        }

        private IEnumerator AnimateLoadingTextRoutine()
        {
            int dotCount = 0;
            var wait = new WaitForSecondsRealtime(dotInterval);

            while (true)
            {
                string dots = new string('.', dotCount);
                loadingText.text = $"{baseText}{dots}";
                dotCount = (dotCount + 1) % (maxDots + 1);
                yield return wait;
            }
        }

        private IEnumerator LoadingFlowRoutine()
        {
            float elapsed = 0f;

            if (loadNextScene && !string.IsNullOrEmpty(targetSceneName))
            {
                AsyncOperation asyncOp = SceneManager.LoadSceneAsync(targetSceneName);
                asyncOp.allowSceneActivation = false;

                while (asyncOp.progress < 0.9f || elapsed < minDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                // Fade out antes de cambiar de escena
                yield return FadeCanvasGroup(1f, 0f, fadeOutDuration);

                if (_textRoutine != null)
                {
                    StopCoroutine(_textRoutine);
                }

                asyncOp.allowSceneActivation = true;
            }
            else
            {
                // Modo Overlay (por ejemplo dentro de MainMenu)
                while (elapsed < minDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                yield return FadeCanvasGroup(1f, 0f, fadeOutDuration);

                if (_textRoutine != null)
                {
                    StopCoroutine(_textRoutine);
                }

                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                gameObject.SetActive(false);
            }
        }

        private IEnumerator FadeCanvasGroup(float from, float to, float duration)
        {
            if (canvasGroup == null || duration <= 0f)
            {
                if (canvasGroup != null) canvasGroup.alpha = to;
                yield break;
            }

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, timer / duration);
                yield return null;
            }

            canvasGroup.alpha = to;
        }

        /// <summary>
        /// Permite reiniciar la bandera estatica si se necesita forzar la pantalla de carga (por ejemplo para pruebas).
        /// </summary>
        public static void ResetStartupFlag()
        {
            _hasShownStartupLoading = false;
        }
    }
}
