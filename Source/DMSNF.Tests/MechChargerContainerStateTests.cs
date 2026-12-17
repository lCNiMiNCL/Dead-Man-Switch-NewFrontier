using DMSNF.MechCharger;

namespace DMSNF.Tests
{
    public class MechChargerContainerStateTests
    {
        [Fact]
        public void Update_AlwaysEmpty_DoesNotReset()
        {
            var state = new MechChargerContainerState();

            Assert.False(state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f));
            Assert.False(state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f));
        }

        [Fact]
        public void Update_HasContents_DoesNotReset()
        {
            var state = new MechChargerContainerState();

            Assert.False(state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f));
            Assert.False(state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f));
        }

        [Fact]
        public void Update_BecomesEmptyWithFullProgress_Resets()
        {
            var state = new MechChargerContainerState();
            state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f);

            Assert.True(state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f));
        }

        [Fact]
        public void Update_BecomesEmptyWithPartialProgress_DoesNotReset()
        {
            var state = new MechChargerContainerState();
            state.Update(hasContents: true, wasteProduced: 100f, stackLimit: 200f);

            Assert.False(state.Update(hasContents: false, wasteProduced: 100f, stackLimit: 200f));
        }

        [Fact]
        public void Update_AfterReset_DoesNotResetAgainWhileStaysEmpty()
        {
            var state = new MechChargerContainerState();
            state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f);

            Assert.True(state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f));
            Assert.False(state.Update(hasContents: false, wasteProduced: 0f, stackLimit: 200f));
        }

        [Fact]
        public void Update_BecomesEmptyThenHasContents_DoesNotReset()
        {
            var state = new MechChargerContainerState();
            state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f);
            state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f);

            Assert.False(state.Update(hasContents: true, wasteProduced: 0f, stackLimit: 200f));
        }

        [Fact]
        public void Reset_ClearsTracking()
        {
            var state = new MechChargerContainerState();
            state.Update(hasContents: true, wasteProduced: 200f, stackLimit: 200f);

            state.Reset();

            Assert.False(state.Update(hasContents: false, wasteProduced: 200f, stackLimit: 200f));
        }
    }
}
