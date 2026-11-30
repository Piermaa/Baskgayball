using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class CoinsCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI coinsText;

    private Coroutine rollCoroutine;
    private bool isRolling = false;
    private int displayedCoins = 0;

    public int DisplayedCoins => displayedCoins;
    public bool IsRolling => isRolling;

    private void Awake()
    {
        if (coinsText == null)
        {
            coinsText = GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    private void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.CoinsMng != null)
        {
            GameManager.Instance.CoinsMng.OnCoinsChanged += CoinsMng_OnCoinsChanged;
            if (!isRolling)
            {
                SetText(GameManager.Instance.CoinsMng.Coins);
            }
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null && GameManager.Instance.CoinsMng != null)
        {
            GameManager.Instance.CoinsMng.OnCoinsChanged -= CoinsMng_OnCoinsChanged;
        }

        if (rollCoroutine != null)
        {
            StopCoroutine(rollCoroutine);
            rollCoroutine = null;
        }
    }

    private void CoinsMng_OnCoinsChanged(int obj)
    {
        if (!isRolling)
        {
            SetText(obj);
        }
    }

    public void SetText(int amount)
    {
        displayedCoins = amount;
        if (coinsText != null)
        {
            coinsText.text = amount.ToString();
        }
    }

    public void RollCoins(int fromAmount, int toAmount, float duration, Action onComplete = null)
    {
        if (rollCoroutine != null)
        {
            StopCoroutine(rollCoroutine);
        }

        rollCoroutine = StartCoroutine(RollRoutine(fromAmount, toAmount, duration, onComplete));
    }

    private IEnumerator RollRoutine(int fromAmount, int toAmount, float duration, Action onComplete)
    {
        isRolling = true;
        SetText(fromAmount);

        if (duration <= 0f)
        {
            SetText(toAmount);
            isRolling = false;
            rollCoroutine = null;
            onComplete?.Invoke();
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            int current = Mathf.RoundToInt(Mathf.Lerp(fromAmount, toAmount, smoothT));
            SetText(current);
            yield return null;
        }

        SetText(toAmount);
        isRolling = false;
        rollCoroutine = null;
        onComplete?.Invoke();
    }
}
