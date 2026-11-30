using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class MatchFinishDisplay : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject diplay = null;
    [SerializeField] private GameObject centeredVertBox = null;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI goldText = null;
    [SerializeField] private CoinsCounter coinsCounter = null;

    [Header("Timings")]
    [Tooltip("Duración de la animación de victoria (en segundos). Por defecto 1:38 a 60fps = 1.63s.")]
    [SerializeField] private float animationDuration = 1.63f;
    [Tooltip("Duración del efecto de conteo rodante de monedas.")]
    [SerializeField] private float coinsRollDuration = 1.2f;

    private bool matchFinished = false;
    private bool coinsAwarded = false;
    private int coinsEarned = 50;
    private int startCoins = 0;
    private Coroutine sequenceCoroutine = null;

    private void Awake()
    {
        FindFallbacksIfMissing();

        if (diplay != null) diplay.SetActive(false);
        if (centeredVertBox != null) centeredVertBox.SetActive(false);
    }

    private void FindFallbacksIfMissing()
    {
        if (diplay == null)
        {
            Transform t = transform.Find("Container");
            if (t != null) diplay = t.gameObject;
        }

        if (centeredVertBox == null && diplay != null)
        {
            Transform t = diplay.transform.Find("CenteredVertBox");
            if (t != null) centeredVertBox = t.gameObject;
        }

        if (goldText == null)
        {
            TextMeshProUGUI[] tmps = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in tmps)
            {
                if (tmp.gameObject.name == "GoldText")
                {
                    goldText = tmp;
                    break;
                }
            }
        }

        if (coinsCounter == null)
        {
            coinsCounter = GetComponentInChildren<CoinsCounter>(true);
        }
    }

    private void OnEnable()
    {
        GlobalEvents.OnFinishMatch += HandleFinishMatch;
        GlobalEvents.OnPostMatchAdClosed += HandlePostMatchAdClosed;
    }

    private void OnDisable()
    {
        GlobalEvents.OnFinishMatch -= HandleFinishMatch;
        GlobalEvents.OnPostMatchAdClosed -= HandlePostMatchAdClosed;

        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }

        // Si la escena cambia o se cierra antes de terminar el conteo, aseguramos entregar las monedas
        if (matchFinished && !coinsAwarded)
        {
            AwardCoins();
        }
    }

    private void HandleFinishMatch()
    {
        matchFinished = true;
        coinsAwarded = false;

        coinsEarned = RoundManager.Instance != null ? RoundManager.Instance.CoinsToAddWhenMatchEnds : 50;
        startCoins = (GameManager.Instance != null && GameManager.Instance.CoinsMng != null)
            ? GameManager.Instance.CoinsMng.Coins
            : 0;

        // Mantener oculto mientras se reproduce el anuncio
        if (diplay != null) diplay.SetActive(false);
        if (centeredVertBox != null) centeredVertBox.SetActive(false);

        HidePauseButton();
    }

    private void HidePauseButton()
    {
        PauseMenu pauseMenu = FindFirstObjectByType<PauseMenu>();
        if (pauseMenu != null && pauseMenu.PauseHUDButton != null)
        {
            pauseMenu.PauseHUDButton.gameObject.SetActive(false);
        }
    }

    private void HandlePostMatchAdClosed()
    {
        if (!matchFinished) return;

        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
        }
        sequenceCoroutine = StartCoroutine(RewardSequenceRoutine());
    }

    private IEnumerator RewardSequenceRoutine()
    {
        FindFallbacksIfMissing();
        HidePauseButton();

        // 1. Mostrar el contenedor de fin de partida
        if (diplay != null) diplay.SetActive(true);

        // 2. Establecer el contador en las monedas iniciales que tenía antes de ganar
        if (coinsCounter != null)
        {
            coinsCounter.SetText(startCoins);
        }

        // 3. Escribir el monto ganado en GoldText
        if (goldText != null)
        {
            goldText.text = $"+{coinsEarned}";
        }

        // 4. Activar CenteredVertBox para disparar la animación de victoria
        if (centeredVertBox != null)
        {
            centeredVertBox.SetActive(true);
        }

        // 5. Esperar a que la animación termine (usa tiempo real para no verse afectado por timeScale)
        yield return new WaitForSecondsRealtime(animationDuration);

        // 6. Hacer rodar los números del contador de monedas
        int targetCoins = startCoins + coinsEarned;
        if (coinsCounter != null)
        {
            coinsCounter.RollCoins(startCoins, targetCoins, coinsRollDuration, () =>
            {
                AwardCoins();
            });
        }
        else
        {
            AwardCoins();
        }

        sequenceCoroutine = null;
    }

    private void AwardCoins()
    {
        if (coinsAwarded) return;
        coinsAwarded = true;

        if (GameManager.Instance != null && GameManager.Instance.CoinsMng != null)
        {
            GameManager.Instance.CoinsMng.AddCoins(coinsEarned);
            GameManager.Instance.SaveGame();
        }
    }
}
