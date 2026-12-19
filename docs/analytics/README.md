# Analytics and crashes

Tester data goes to GameAnalytics (SDK 8.4.0, `com.gameanalytics.sdk` in `unity/SnackJam/Packages/manifest.json`).
All calls go through `unity/SnackJam/Assets/_Project/Scripts/Game/Analytics.cs`. It sends nothing in the editor, in tests, or until keys are set.

## Setup (once, your account)

1. Create a free account at gameanalytics.com, then a studio, then a game named Snack Jam (iOS).
2. Open the Unity project, then use Window → GameAnalytics → Select Settings. That creates `Assets/Resources/GameAnalytics/Settings.asset`.
3. Under Setup, add the iOS platform, then log in and pick the game, or paste its Game Key and Secret Key. Add Android the same way later.
4. Build. Events show in the GameAnalytics dashboard within minutes; the funnel views fill in after about a day.

The keys sit in the Settings asset inside the app. That is how GameAnalytics works: they only allow sending events, not reading data.

## What is sent

| Event | GameAnalytics type | Example |
|---|---|---|
| Level started | Progression Start | `night` / `level_006` |
| Level won | Progression Complete, score = tips | `night` / `level_006`, 42 |
| Stuck (lose screen) | Progression Fail, score = trucks left | `night` / `level_006`, 3 |
| Left a level unfinished | Design | `level:quit:level_006` |
| Booster used | Design | `booster:hint:level_006`, `booster:tray:…`, `booster:undo:…` |
| Coins earned | Resource Source | `coins`, 42, `win`, `level_006` / `pack`, `com.snackjam.game.coins500` / `reward`, `daily` or `crate` |
| Coins spent | Resource Sink | `coins`, 150, `booster`, `hint` / `decal`, `stripes` |
| Coins from an ad (double win) | Resource Source | `coins`, N, `ad`, `level_021` |
| Ad watched / shown | Design | `ad:rewarded:{double_coins,extra_tray,hint}:{watched,skipped}`, `ad:interstitial:after_win:shown` |
| Real-money purchase | Business | `INR`, 8900 (cents), `pack`, `com.snackjam.game.coins500` |
| Errors and exceptions | Error (automatic) | message and stack |

A fail stays open: undo can bring the level back, so a later win still counts as a complete.

## Crashes

- **Exceptions and logged errors:** sent by GameAnalytics as error events (Settings → Submit Errors, on by default).
- **Hard crashes** (the app closes): TestFlight collects them from testers' phones. Read them in App Store Connect → TestFlight → Crashes, or in Xcode → Organizer → Crashes.

## What to look at after the playtest

- **Progression funnel by level:** where starts stop turning into wins. That points to a difficulty spike.
- **Quits per level:** a level people walk away from.
- **Fails then wins:** whether undo saves players or they give up.
- **Hint and tray use per level:** levels that need help.
