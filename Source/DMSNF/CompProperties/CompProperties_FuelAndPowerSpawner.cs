using Verse;

namespace DMSNF
{
    public class CompProperties_FuelAndPowerSpawner : CompProperties
    {
        public ThingDef thingToSpawn = null!;
        public int spawnCount = 1;
        public int spawnIntervalTicks = 60000;
        public bool writeTimeLeftToSpawn = true;

        public int checkIntervalTicks = 60;

        public CompProperties_FuelAndPowerSpawner()
        {
            this.compClass = typeof(CompFuelAndPowerSpawner);
        }
    }
}
