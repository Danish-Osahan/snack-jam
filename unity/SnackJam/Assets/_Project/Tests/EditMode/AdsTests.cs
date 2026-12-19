using NUnit.Framework;
using SnackJam.Game;

public class AdsTests
{
    [Test]
    public void InterstitialsWaitForLevel15ThenEveryThirdLevelAndTwoMinutes()
    {
        Assert.IsFalse(Ads.InterstitialDue(14, -99, 1000, -999), "never before level 15");
        Assert.IsTrue(Ads.InterstitialDue(15, -99, 1000, -999));
        Assert.IsFalse(Ads.InterstitialDue(17, 15, 1000, 0), "one per 3 levels");
        Assert.IsFalse(Ads.InterstitialDue(18, 15, 100, 0), "one per 120 s");
        Assert.IsTrue(Ads.InterstitialDue(18, 15, 120, 0));
    }
}
