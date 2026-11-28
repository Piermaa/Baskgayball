using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

public class RewardedAdManager : MonoBehaviour
{
    public static RewardedAdManager Instance { get; private set; }

    public event Action OnAdAvailabilityChanged;

    [Header("Optional Coin Reward Config")]
    [SerializeField] private int coinsRewardAmount = 10;

    private RewardedAd rewardedAd;
    private bool isInitialized;
    private bool isLoading;

    public bool IsRewardedAdReady => rewardedAd != null && rewardedAd.CanShowAd();

    public static RewardedAdManager GetOrCreateInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        RewardedAdManager existing = FindFirstObjectByType<RewardedAdManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("RewardedAdManager");
        Instance = go.AddComponent<RewardedAdManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        MobileAdsEventExecutor.Initialize();
    }

    private void Start()
    {
        MobileAds.Initialize(_ =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (this == null)
                {
                    return;
                }

                isInitialized = true;
                LoadRewarded();
            });
        });
    }

    private string GetRewardedAdUnitId()
    {
#if UNITY_ANDROID
        return "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IOS
        return "ca-app-pub-3940256099942544/1712485313";
#else
        return "unused";
#endif
    }

    public void EnsureAdLoaded()
    {
        if (!IsRewardedAdReady && !isLoading && isInitialized)
        {
            LoadRewarded();
        }
    }

    public void LoadRewarded()
    {
        if (isLoading)
        {
            return;
        }

        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
            OnAdAvailabilityChanged?.Invoke();
        }

        isLoading = true;
        AdRequest request = new AdRequest();

        RewardedAd.Load(
            GetRewardedAdUnitId(),
            request,
            (RewardedAd ad, LoadAdError error) =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    isLoading = false;

                    if (error != null)
                    {
                        Debug.LogError($"Error cargando Rewarded: {error}");
                        OnAdAvailabilityChanged?.Invoke();
                        return;
                    }

                    if (this == null)
                    {
                        ad.Destroy();
                        return;
                    }

                    rewardedAd = ad;
                    RegisterRewardedEvents(ad);

                    Debug.Log("Rewarded cargado");
                    OnAdAvailabilityChanged?.Invoke();
                });
            }
        );
    }

    public bool ShowRewarded(Action onRewardEarned = null)
    {
        if (!IsRewardedAdReady)
        {
            Debug.Log("Rewarded no disponible");
            EnsureAdLoaded();
            return false;
        }

        rewardedAd.Show(reward =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.Log($"Recompensa recibida: {reward.Amount} ({reward.Type})");
                onRewardEarned?.Invoke();
            });
        });

        return true;
    }

    public bool ShowRewardedForSkin(int skinIndex, Action onUnlocked = null)
    {
        return ShowRewarded(() =>
        {
            if (GameManager.Instance != null && GameManager.Instance.CosmeticsMng != null)
            {
                if (GameManager.Instance.CosmeticsMng.UnlockSkin(skinIndex))
                {
                    onUnlocked?.Invoke();
                }
            }
        });
    }

    public void ShowRewardedForCoins()
    {
        ShowRewarded(() =>
        {
            if (GameManager.Instance != null && GameManager.Instance.CoinsMng != null)
            {
                GameManager.Instance.CoinsMng.AddCoins(coinsRewardAmount);
                GameManager.Instance.SaveGame();
            }
        });
    }

    private void RegisterRewardedEvents(RewardedAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                ad.Destroy();
                if (rewardedAd == ad)
                {
                    rewardedAd = null;
                }

                Debug.Log("Rewarded cerrado");
                OnAdAvailabilityChanged?.Invoke();

                if (this != null)
                {
                    LoadRewarded();
                }
            });
        };

        ad.OnAdFullScreenContentFailed += error =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogError($"Error mostrando Rewarded: {error}");
                ad.Destroy();
                if (rewardedAd == ad)
                {
                    rewardedAd = null;
                }

                OnAdAvailabilityChanged?.Invoke();

                if (this != null)
                {
                    LoadRewarded();
                }
            });
        };
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
        }
    }
}
