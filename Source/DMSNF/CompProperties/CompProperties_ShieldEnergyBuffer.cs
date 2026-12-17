using Verse;

namespace DMSNF
{
    public class CompProperties_ShieldEnergyBuffer : CompProperties_PowerBuffer
    {
        public string shieldOnIconPath = "UI/ShieldTurnOn";
        public string shieldOffIconPath = "UI/ShieldTurnOff";

        public CompProperties_ShieldEnergyBuffer()
        {
            compClass = typeof(CompShieldEnergyBuffer);
        }
    }
}
