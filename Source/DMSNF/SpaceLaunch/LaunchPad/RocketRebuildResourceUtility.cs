using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    internal static class RocketRebuildResourceUtility
    {
        private struct Need
        {
            public ThingDef Def;
            public int Amount;
        }

        internal static bool HasEnough(Map map, RocketRebuildCost cost)
        {
            if (map == null || cost == null)
                return false;

            List<Need> needs = BuildNeeds(cost);
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (CountOnMap(map, need.Def) < need.Amount)
                    return false;
            }
            return true;
        }

        internal static bool TryGetMissingSummary(Map map, RocketRebuildCost cost, out string summary)
        {
            summary = string.Empty;
            if (map == null || cost == null)
                return true;

            List<Need> needs = BuildNeeds(cost);
            StringBuilder sb = new StringBuilder();
            bool hasMissing = false;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                int available = CountOnMap(map, need.Def);
                if (available >= need.Amount)
                    continue;

                hasMissing = true;
                int missing = need.Amount - available;
                if (sb.Length > 0)
                    sb.AppendLine();
                sb.Append("RebuildMissingMaterialsLine".Translate(need.Def.label, available, need.Amount, missing));
            }

            summary = sb.ToString();
            return hasMissing;
        }

        internal static int CountOnMap(Map map, ThingDef def)
        {
            if (map == null || def == null)
                return 0;

            int total = 0;
            List<Thing> things = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t.Spawned)
                    total += t.stackCount;
            }
            return total;
        }

        private static List<Need> BuildNeeds(RocketRebuildCost cost)
        {
            List<Need> list = new List<Need>
            {
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("Tungsteel"), Amount = cost.Tungsteel },
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("Steel"), Amount = cost.Steel },
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("Plasteel"), Amount = cost.Plasteel },
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("Plasfiber"), Amount = cost.Plasfiber },
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial"), Amount = cost.ComponentIndustrial },
                new Need { Def = DefDatabase<ThingDef>.GetNamedSilentFail("ComponentSpacer"), Amount = cost.ComponentSpacer }
            };

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].Def == null || list[i].Amount <= 0)
                {
                    list.RemoveAt(i);
                }
            }
            return list;
        }
    }
}
