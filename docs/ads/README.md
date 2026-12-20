# Ads (Unity)

Google Mobile Ads 11.7.0 (OpenUPM) + External Dependency Manager. Code: `unity/SnackJam/Assets/_Project/Scripts/Game/Ads.cs`.
Rules are Master Plan §6.1; the pacing rule is tested in `Tests/EditMode/AdsTests.cs`.

## What players see

| Placement | Where | Rule |
|---|---|---|
| Rewarded `double_coins` | Win card, "Double to N · watch an ad" (canvas 57) | Optional, once per win |
| Rewarded `extra_tray` / `hint` | Buy sheet when out of a booster (canvas 58) | Optional, one ad booster per level |
| Interstitial `after_win` | Tapping Next after a win | From level 15, at most every 3 levels and 120 s. Never in a level, after a loss, on the session's first win, or within 120 s of a rewarded ad |

## Consent

Nothing loads before consent. Order at launch, only once the tutorial (levels 1–3) is beaten:
1. Google UMP: shows the GDPR/US-state form where the law needs it (configure messages in AdMob → Privacy & messaging).
2. Apple's tracking prompt (`Plugins/iOS/Tracking.mm`). Ads load whatever the answer.
Settings → Privacy reopens Google's privacy options.

## Before release (owner)

1. Create the app in AdMob (iOS + Android). Copy the **app IDs** into `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`
   (Unity: Assets → Google Mobile Ads → Settings). They are Google's test IDs now.
2. Create one rewarded and one interstitial **ad unit** per platform; replace the test unit IDs at the top of `Ads.cs`.
3. AdMob → Privacy & messaging: create the GDPR message and the IDFA explainer.
4. Host `site/app-ads.txt` (put your publisher ID in) and `site/privacy.html` (add the date and a support email) on the website listed in both stores.
5. App Store privacy labels and Play Data Safety: declare advertising data (device ID, usage, coarse location).

Never click your own live ads; test on a device with the test IDs or with your device registered as a test device.

## Building iOS

EDM adds Google's iOS SDK through Swift Package Manager and writes a Podfile. Build `Builds/iOS-*/Unity-iPhone.xcworkspace`, not the `.xcodeproj`.
