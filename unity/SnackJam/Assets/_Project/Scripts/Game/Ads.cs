using System;
using UnityEngine;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SnackJam.Game
{
    /// <summary>
    /// Every ad goes through here (Master Plan §6). Consent comes first: Google's form where the law asks for it (UMP),
    /// then Apple's tracking prompt; nothing loads before that. Rewarded ads are always the player's choice. One
    /// interstitial after a win, from level 15, at most every 3 levels and 120 s; never in a level or after a loss.
    /// In the editor and in tests a rewarded ad "plays" at once and interstitials never show.
    /// Ad unit IDs are Google's test units; real ones replace them before release (docs/ads/README.md).
    /// </summary>
    public static class Ads
    {
        public const int FirstInterstitialLevel = 15, LevelsBetween = 3;
        public const float SecondsBetween = 120;

        /// <summary>
        /// The interstitial pacing rule on its own, so it can be tested. Courtesy: never on the session's first win
        /// (lastLevel &lt; 0 until then), and the clock restarts after any rewarded ad the player chose to watch.
        /// </summary>
        public static bool InterstitialDue(int level, int lastLevel, float now, float lastTime) =>
            level >= FirstInterstitialLevel && lastLevel >= 0 && level - lastLevel >= LevelsBetween && now - lastTime >= SecondsBetween;

        static int lastLevel = -1;
        static float lastTime = -999;

        /// <summary>Is an interstitial due after this win? The session's first win only starts the count.</summary>
        static bool Due(int level)
        {
            if (lastLevel < 0) lastLevel = level;
            return InterstitialDue(level, lastLevel, Time.realtimeSinceStartup, lastTime);
        }

        /// <summary>A rewarded ad just ran: no forced ad for another SecondsBetween.</summary>
        static void Watched() => lastTime = Time.realtimeSinceStartup;

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
#if UNITY_ANDROID
        const string RewardedId = "ca-app-pub-3940256099942544/5224354917", InterstitialId = "ca-app-pub-3940256099942544/1033173712";
#else
        const string RewardedId = "ca-app-pub-3940256099942544/1712485313", InterstitialId = "ca-app-pub-3940256099942544/4411468910";
#endif
        static RewardedAd rewarded;
        static InterstitialAd interstitial;
        static bool started, ready, loadingRewarded, loadingInterstitial;
        static float rewardedFailedAt = -999;

        static System.Threading.SynchronizationContext unity; // Unity's main thread; SDK callbacks may come from others

        static void Main(Action a) => unity.Post(_ => a(), null);

        public static void Start()
        {
            if (started) return;
            started = true;
            unity = System.Threading.SynchronizationContext.Current;
            ConsentInformation.Update(new ConsentRequestParameters(), _ => Main(() =>
                ConsentForm.LoadAndShowConsentFormIfRequired(_ => Main(() => Track(() =>
                {
                    if (!ConsentInformation.CanRequestAds()) return;
                    MobileAds.Initialize(_ => Main(() => { ready = true; LoadRewarded(); LoadInterstitial(); }));
                })))));
        }

        public static bool PrivacyOptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public static void ShowPrivacyOptions(Action done) => ConsentForm.ShowPrivacyOptionsForm(_ => Main(done));

        public static bool RewardedReady
        {
            get
            {
                if (rewarded == null) LoadRewarded(); // a failed load tries again the next time a button asks
                return rewarded != null && rewarded.CanShowAd();
            }
        }

        static void LoadRewarded()
        {
            if (!ready || loadingRewarded || rewarded != null || Time.realtimeSinceStartup - rewardedFailedAt < 30) return; // ponytail: fixed 30 s backoff
            loadingRewarded = true;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) => Main(() => { loadingRewarded = false; if (error == null) rewarded = ad; else rewardedFailedAt = Time.realtimeSinceStartup; }));
        }

        static void LoadInterstitial()
        {
            if (!ready || loadingInterstitial || interstitial != null) return;
            loadingInterstitial = true;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) => Main(() => { loadingInterstitial = false; if (error == null) interstitial = ad; }));
        }

        /// <summary>Plays a rewarded ad; done(true) only if it was watched to the reward.</summary>
        public static void ShowRewarded(string placement, Action<bool> done)
        {
            if (!RewardedReady) { done(false); return; }
            var ad = rewarded;
            rewarded = null;
            var earned = false;
            ad.OnAdFullScreenContentClosed += () => Main(() => { ad.Destroy(); Watched(); Analytics.Ad("rewarded", placement, earned); done(earned); LoadRewarded(); });
            ad.OnAdFullScreenContentFailed += _ => Main(() => { ad.Destroy(); done(false); LoadRewarded(); });
            ad.Show(_ => earned = true);
        }

        /// <summary>After a win, before the next level: maybe one interstitial, then carry on.</summary>
        public static void AfterWin(int level, Action then)
        {
            if (!Due(level) || interstitial == null || !interstitial.CanShowAd())
            {
                LoadInterstitial();
                then();
                return;
            }
            lastLevel = level;
            lastTime = Time.realtimeSinceStartup;
            var ad = interstitial;
            interstitial = null;
            ad.OnAdFullScreenContentClosed += () => Main(() => { ad.Destroy(); then(); LoadInterstitial(); });
            ad.OnAdFullScreenContentFailed += _ => Main(() => { ad.Destroy(); then(); LoadInterstitial(); });
            Analytics.Ad("interstitial", "after_win", true);
            ad.Show();
        }

#if UNITY_IOS
        delegate void TrackDone(int status);
        [DllImport("__Internal")] static extern void SnackJamRequestTracking(TrackDone done);
        static Action afterTrack;

        [AOT.MonoPInvokeCallback(typeof(TrackDone))]
        static void Tracked(int status) => Main(() => { var a = afterTrack; afterTrack = null; a?.Invoke(); });

        /// <summary>Apple's tracking prompt (Plugins/iOS/Tracking.mm); ads load whatever the answer.</summary>
        static void Track(Action then) { afterTrack = then; SnackJamRequestTracking(Tracked); }
#else
        static void Track(Action then) => then();
#endif
#else
        public static void Start() { }
        public static bool PrivacyOptionsRequired => false;
        public static void ShowPrivacyOptions(Action done) => done();
        public static bool RewardedReady => true;

        public static void ShowRewarded(string placement, Action<bool> done)
        {
            Watched();
            Analytics.Ad("rewarded", placement, true);
            done(true);
        }

        public static void AfterWin(int level, Action then)
        {
            if (Due(level)) { lastLevel = level; lastTime = Time.realtimeSinceStartup; }
            then();
        }
#endif
    }
}
