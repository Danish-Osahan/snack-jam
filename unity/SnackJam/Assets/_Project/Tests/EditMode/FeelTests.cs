using NUnit.Framework;
using SnackJam.Game;

namespace SnackJam.Tests
{
    public class FeelTests
    {
        [Test]
        public void MusicLoopsAreAudibleAndDoNotClip([Values(0, 1, 2, 3, 4, 5, 6, 7)] int world)
        {
            var peak = Feel.TunePeak(world);
            Assert.That(peak, Is.InRange(0.1f, 0.98f));
        }
    }
}
