# In-app purchases

The game sells through Unity IAP 5 (`unity/SnackJam/Assets/_Project/Scripts/Game/Store.cs`). Every product is a **consumable**: buying it adds to the wallet, and it can be bought again.

## Products to create in App Store Connect

App: bundle id `com.snackjam.game`. In App Store Connect: the app's page, then Monetization → In-App Purchases → `+` → Consumable.

| Product ID | Reference name | Gives | Price |
|---|---|---|---|
| `com.snackjam.game.coins500` | Coins 500 | 500 coins | $0.99 |
| `com.snackjam.game.coins1500` | Coins 1500 | 1,500 coins | $2.99 |
| `com.snackjam.game.coins4000` | Coins 4000 | 4,000 coins | $6.99 |
| `com.snackjam.game.bundle` | World bundle | 2,000 coins + 3 extra bays | $2.99 |

Each needs a display name, a description, a price and a review screenshot (a Shop capture works). The Product IDs must match exactly. The game shows the store's local price once it has loaded, and the dollar price above until then.

The Paid Apps agreement (Business section) must be active before products load, even in TestFlight.

## Testing

- **Unity editor:** a fake store approves every purchase at once (`IAP_FAKE_STORE_DEFAULT` in Player settings). `PlayLevelTests.BuysACoinPackFromTheFakeStore` covers it.
- **iOS simulator:** use a StoreKit configuration file in Xcode, or the products do not load and the price button says "Store offline".
- **TestFlight:** purchases are free, and nothing is charged.
- **Sandbox:** create a sandbox tester under Users and Access → Sandbox, and sign in with it on the device under Settings → App Store → Sandbox Account.

## Not built yet

- Receipt validation. A cheater on a jailbroken phone can fake purchases. Add server validation before ads or a large audience.
- Restore. It is not needed for consumables, and Apple only requires it for non-consumables and subscriptions.
