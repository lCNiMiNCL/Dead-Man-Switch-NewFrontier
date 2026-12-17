namespace DMSNF.Tests
{
    public class RailBaseStationMathTests
    {
        [Fact]
        public void HasCapacity_AllowsBelowCapacity()
        {
            Assert.True(RailBaseStationMath.HasCapacity(0, 2));
            Assert.True(RailBaseStationMath.HasCapacity(1, 2));
            Assert.False(RailBaseStationMath.HasCapacity(2, 2));
        }

        [Fact]
        public void AccumulateWork_ClampsToRequired()
        {
            Assert.Equal(100, RailBaseStationMath.AccumulateWork(50, 50, 100));
            Assert.Equal(100, RailBaseStationMath.AccumulateWork(90, 30, 100));
        }

        [Fact]
        public void IsWorkComplete_UsesRequired()
        {
            Assert.False(RailBaseStationMath.IsWorkComplete(99, 100));
            Assert.True(RailBaseStationMath.IsWorkComplete(100, 100));
        }

        [Fact]
        public void ShouldAutoRelease_RequiresEnabledRepairedAndThreshold()
        {
            Assert.True(RailBaseStationMath.ShouldAutoRelease(true, true, 0.8f, 0.8f));
            Assert.False(RailBaseStationMath.ShouldAutoRelease(false, true, 1f, 0.8f));
            Assert.False(RailBaseStationMath.ShouldAutoRelease(true, false, 1f, 0.8f));
            Assert.False(RailBaseStationMath.ShouldAutoRelease(true, true, 0.79f, 0.8f));
        }

        [Fact]
        public void ShouldAutoDock_OnlyWhenNeededRequiresServiceAndReleaseEnabled()
        {
            Assert.True(RailBaseStationMath.ShouldAutoDock(true, true, true, false));
            Assert.True(RailBaseStationMath.ShouldAutoDock(true, true, false, true));
            Assert.False(RailBaseStationMath.ShouldAutoDock(true, true, false, false));
            Assert.False(RailBaseStationMath.ShouldAutoDock(true, false, true, true));
            Assert.True(RailBaseStationMath.ShouldAutoDock(false, false, false, false));
        }

        [Fact]
        public void Clamp01_BoundsValue()
        {
            Assert.Equal(0f, RailBaseStationMath.Clamp01(-1f));
            Assert.Equal(0.5f, RailBaseStationMath.Clamp01(0.5f));
            Assert.Equal(1f, RailBaseStationMath.Clamp01(2f));
        }
    }
}
