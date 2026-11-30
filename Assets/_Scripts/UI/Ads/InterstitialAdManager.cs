using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

public class InterstitialAdManager : MonoBehaviour
{
    private InterstitialAd interstitialAd;
    private bool isShowingForMatchEnd = false;

    private void Start()
    {
        MobileAds.Initialize(_ =>
        {
            if (this != null)
            {
                LoadInterstitial();
            }
        });
    }

    private void OnEnable()
    {
        GlobalEvents.OnStartMatch += GlobalEvents_OnStartMatch;
        GlobalEvents.OnFinishMatch += GlobalEvents_OnFinishMatch;
    }

    private void OnDisable()
    {
        GlobalEvents.OnStartMatch -= GlobalEvents_OnStartMatch;
        GlobalEvents.OnFinishMatch -= GlobalEvents_OnFinishMatch;
    }

    private void GlobalEvents_OnStartMatch()
    {
        if (interstitialAd == null)
        {
            LoadInterstitial();
        }
    }

    private void GlobalEvents_OnFinishMatch()
    {
        ShowInterstitial();
    }

    private string GetInterstitialAdUnitId()
    {
#if UNITY_ANDROID
        return "ca-app-pub-3940256099942544/1033173712";
#elif UNITY_IOS
        return "ca-app-pub-3940256099942544/4411468910";
#else
        return "unused";
#endif
    }

    public void LoadInterstitial()
    {
        if (interstitialAd != null)
        {
            interstitialAd.Destroy();
            interstitialAd = null;
        }

        AdRequest request = new AdRequest();

        InterstitialAd.Load(
            GetInterstitialAdUnitId(),
            request,
            (InterstitialAd ad, LoadAdError error) =>
            {
                if (error != null)
                {
                    Debug.LogError(
                        $"Interstitial did not load. Error: {error}"
                    );

                    return;
                }

                if (this == null)
                {
                    ad.Destroy();
                    return;
                }

                interstitialAd = ad;

                RegisterInterstitialEvents();
            }
        );
    }

    public void ShowInterstitial()
    {
        if (
            interstitialAd == null ||
            !interstitialAd.CanShowAd()
        )
        {
            Debug.Log("Interstitial unavailable, skipping to reward sequence.");
            GlobalEvents.DispatchPostMatchAdClosed();
            return;
        }

        isShowingForMatchEnd = true;
        interstitialAd.Show();
    }

    private void RegisterInterstitialEvents()
    {
        interstitialAd.OnAdFullScreenContentClosed += () =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (interstitialAd != null)
                {
                    interstitialAd.Destroy();
                    interstitialAd = null;
                }
                LoadInterstitial();

                if (isShowingForMatchEnd)
                {
                    isShowingForMatchEnd = false;
                    GlobalEvents.DispatchPostMatchAdClosed();
                }
            });
        };

        interstitialAd.OnAdFullScreenContentFailed += error =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.Log(
                    $"Error showing interstitial: {error}"
                );
                if (interstitialAd != null)
                {
                    interstitialAd.Destroy();
                    interstitialAd = null;
                }
                LoadInterstitial();

                if (isShowingForMatchEnd)
                {
                    isShowingForMatchEnd = false;
                    GlobalEvents.DispatchPostMatchAdClosed();
                }
            });
        };
    }

    private void OnDestroy()
    {
        if (interstitialAd != null)
        {
            interstitialAd.Destroy();
            interstitialAd = null;
        }
    }
}
