using NUnit.Framework;

namespace PearlHunters.Tests
{
    public class HeadHeightTests
    {
        [Test]
        public void FallsBackOnlyWhenHeadStaysLow()
        {
            Assert.IsFalse(HeadHeightGuard.ShouldFallBack(1.5f, 10f), "normal standing height");
            Assert.IsFalse(HeadHeightGuard.ShouldFallBack(0.1f, 1f), "brief dip is ignored");
            Assert.IsTrue(HeadHeightGuard.ShouldFallBack(0.1f, HeadHeightGuard.HoldSeconds), "stuck in the floor");
            Assert.IsFalse(HeadHeightGuard.ShouldFallBack(0.9f, 10f), "seated play is fine");
        }
    }
}
