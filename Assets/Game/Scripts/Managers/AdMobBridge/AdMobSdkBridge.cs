using System;
using System.Collections.Generic;
using UnityEngine;
#if HAS_GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace GameAdsBridge
{
    /// <summary>
    /// Isolates Google Mobile Ads (AdMob) SDK calls behind UPM versionDefines so the project
    /// compiles seamlessly before and after com.google.ads.mobile is resolved.
    /// </summary>
    public sealed class AdMobSdkBridge
    {
        public static bool IsSdkInstalled
        {
            get
            {
#if HAS_GOOGLE_MOBILE_ADS
                return true;
#else
                return false;
#endif
            }
        }

        public bool IsInitialized { get; private set; }

#if HAS_GOOGLE_MOBILE_ADS
        private static bool s_sdkInitialized;
        private static bool s_sdkInitializing;
        private static readonly List<Action<bool>> s_pendingInitCallbacks = new List<Action<bool>>();

        private RewardedAd rewardedAd;
        private InterstitialAd interstitialAd;
        private BannerView bannerView;
        private bool isDisposed;
#endif

        public void Initialize(string appId, bool isLiveMode, Action<bool> onInitialized)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (isDisposed)
            {
                IsInitialized = false;
                onInitialized?.Invoke(false);
                return;
            }

            if (s_sdkInitialized)
            {
                IsInitialized = true;
                onInitialized?.Invoke(true);
                return;
            }

            if (onInitialized != null)
            {
                s_pendingInitCallbacks.Add(onInitialized);
            }

            if (s_sdkInitializing) return;
            s_sdkInitializing = true;

            try
            {
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
                MobileAds.Initialize((InitializationStatus status) =>
                {
                    s_sdkInitializing = false;
                    s_sdkInitialized = status != null;
                    if (!isDisposed)
                    {
                        IsInitialized = s_sdkInitialized;
                    }

                    var snapshot = s_pendingInitCallbacks.ToArray();
                    s_pendingInitCallbacks.Clear();
                    for (int i = 0; i < snapshot.Length; i++)
                    {
                        try { snapshot[i]?.Invoke(s_sdkInitialized); } catch { }
                    }
                });
            }
            catch (Exception ex)
            {
                s_sdkInitializing = false;
                Debug.LogWarning($"[AdMobSdkBridge] Initialize failed: {ex.Message}");
                IsInitialized = false;
                var snapshot = s_pendingInitCallbacks.ToArray();
                s_pendingInitCallbacks.Clear();
                for (int i = 0; i < snapshot.Length; i++)
                {
                    try { snapshot[i]?.Invoke(false); } catch { }
                }
            }
#else
            IsInitialized = false;
            onInitialized?.Invoke(false);
#endif
        }

        public void LoadRewarded(string unitId, Action<bool> onLoaded)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (isDisposed)
            {
                onLoaded?.Invoke(false);
                return;
            }

            if (rewardedAd != null)
            {
                try { rewardedAd.Destroy(); } catch { }
                rewardedAd = null;
            }

            if (string.IsNullOrWhiteSpace(unitId))
            {
                onLoaded?.Invoke(false);
                return;
            }

            try
            {
                AdRequest request = new AdRequest();
                RewardedAd.Load(unitId, request, (RewardedAd ad, LoadAdError error) =>
                {
                    try
                    {
                        if (isDisposed)
                        {
                            if (ad != null) { try { ad.Destroy(); } catch { } }
                            return;
                        }
                        if (error != null || ad == null)
                        {
                            Debug.LogWarning($"[AdMobSdkBridge] Rewarded load failed ({unitId}): {error?.GetMessage()}");
                            rewardedAd = null;
                            onLoaded?.Invoke(false);
                            return;
                        }
                        rewardedAd = ad;
                        onLoaded?.Invoke(true);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[AdMobSdkBridge] Rewarded callback skipped: {ex.Message}");
                        try { onLoaded?.Invoke(false); } catch { }
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] Rewarded load exception: {ex.Message}");
                rewardedAd = null;
                onLoaded?.Invoke(false);
            }
#else
            onLoaded?.Invoke(false);
#endif
        }

        public bool IsRewardedReady()
        {
#if HAS_GOOGLE_MOBILE_ADS
            return rewardedAd != null && rewardedAd.CanShowAd();
#else
            return false;
#endif
        }

        public void ShowRewarded(Action onRewarded, Action onClosedOrFailed)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (rewardedAd == null || !rewardedAd.CanShowAd())
            {
                onClosedOrFailed?.Invoke();
                return;
            }

            RewardedAd activeAd = rewardedAd;
            rewardedAd = null;

            bool earnedReward = false;
            bool finished = false;

            void FinishOnce()
            {
                if (finished) return;
                finished = true;
                if (activeAd != null)
                {
                    activeAd.Destroy();
                }
                if (earnedReward)
                {
                    onRewarded?.Invoke();
                }
                else
                {
                    onClosedOrFailed?.Invoke();
                }
            }

            activeAd.OnAdFullScreenContentClosed += FinishOnce;
            activeAd.OnAdFullScreenContentFailed += (AdError err) =>
            {
                Debug.LogWarning($"[AdMobSdkBridge] Rewarded show failed: {err?.GetMessage()}");
                FinishOnce();
            };

            try
            {
                activeAd.Show((Reward reward) =>
                {
                    earnedReward = true;
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] Rewarded exception: {ex.Message}");
                FinishOnce();
            }
#else
            onClosedOrFailed?.Invoke();
#endif
        }

        public void LoadInterstitial(string unitId, Action<bool> onLoaded)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (isDisposed)
            {
                onLoaded?.Invoke(false);
                return;
            }

            if (interstitialAd != null)
            {
                try { interstitialAd.Destroy(); } catch { }
                interstitialAd = null;
            }

            if (string.IsNullOrWhiteSpace(unitId))
            {
                onLoaded?.Invoke(false);
                return;
            }

            try
            {
                AdRequest request = new AdRequest();
                InterstitialAd.Load(unitId, request, (InterstitialAd ad, LoadAdError error) =>
                {
                    try
                    {
                        if (isDisposed)
                        {
                            if (ad != null) { try { ad.Destroy(); } catch { } }
                            return;
                        }
                        if (error != null || ad == null)
                        {
                            Debug.LogWarning($"[AdMobSdkBridge] Interstitial load failed ({unitId}): {error?.GetMessage()}");
                            interstitialAd = null;
                            onLoaded?.Invoke(false);
                            return;
                        }
                        interstitialAd = ad;
                        onLoaded?.Invoke(true);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[AdMobSdkBridge] Interstitial callback skipped: {ex.Message}");
                        try { onLoaded?.Invoke(false); } catch { }
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] Interstitial load exception: {ex.Message}");
                interstitialAd = null;
                onLoaded?.Invoke(false);
            }
#else
            onLoaded?.Invoke(false);
#endif
        }

        public bool IsInterstitialReady()
        {
#if HAS_GOOGLE_MOBILE_ADS
            return interstitialAd != null && interstitialAd.CanShowAd();
#else
            return false;
#endif
        }

        public void ShowInterstitial(Action onClosed)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (interstitialAd == null || !interstitialAd.CanShowAd())
            {
                onClosed?.Invoke();
                return;
            }

            InterstitialAd activeAd = interstitialAd;
            interstitialAd = null;
            bool finished = false;

            void FinishOnce()
            {
                if (finished) return;
                finished = true;
                if (activeAd != null)
                {
                    activeAd.Destroy();
                }
                onClosed?.Invoke();
            }

            activeAd.OnAdFullScreenContentClosed += FinishOnce;
            activeAd.OnAdFullScreenContentFailed += (AdError err) =>
            {
                Debug.LogWarning($"[AdMobSdkBridge] Interstitial show failed: {err?.GetMessage()}");
                FinishOnce();
            };

            try
            {
                activeAd.Show();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] Interstitial exception: {ex.Message}");
                FinishOnce();
            }
#else
            onClosed?.Invoke();
#endif
        }

        public void LoadBanner(string unitId, Action<bool> onLoaded)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (isDisposed)
            {
                onLoaded?.Invoke(false);
                return;
            }

            if (bannerView != null)
            {
                try { bannerView.Destroy(); } catch { }
                bannerView = null;
            }

            if (string.IsNullOrWhiteSpace(unitId))
            {
                onLoaded?.Invoke(false);
                return;
            }

            try
            {
                BannerView pendingBanner = new BannerView(unitId, AdSize.Banner, AdPosition.Bottom);
                bannerView = pendingBanner;
                pendingBanner.OnBannerAdLoaded += () =>
                {
                    try { if (!isDisposed) onLoaded?.Invoke(true); } catch { }
                };
                pendingBanner.OnBannerAdLoadFailed += (LoadAdError err) =>
                {
                    try
                    {
                        Debug.LogWarning($"[AdMobSdkBridge] Banner load failed: {err?.GetMessage()}");
                        if (!isDisposed) onLoaded?.Invoke(false);
                    }
                    catch { }
                };
                pendingBanner.LoadAd(new AdRequest());
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] Banner load exception: {ex.Message}");
                bannerView = null;
                onLoaded?.Invoke(false);
            }
#else
            onLoaded?.Invoke(false);
#endif
        }

        public void SetBannerVisible(bool visible)
        {
#if HAS_GOOGLE_MOBILE_ADS
            if (isDisposed || bannerView == null) return;
            try
            {
                if (visible) bannerView.Show();
                else bannerView.Hide();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobSdkBridge] SetBannerVisible skipped: {ex.Message}");
            }
#endif
        }

        public void Dispose()
        {
#if HAS_GOOGLE_MOBILE_ADS
            isDisposed = true;
            if (rewardedAd != null)
            {
                try { rewardedAd.Destroy(); } catch { }
                rewardedAd = null;
            }
            if (interstitialAd != null)
            {
                try { interstitialAd.Destroy(); } catch { }
                interstitialAd = null;
            }
            if (bannerView != null)
            {
                try { bannerView.Destroy(); } catch { }
                bannerView = null;
            }
#endif
        }
    }
}
