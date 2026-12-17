using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 将返回舱转换为目标火箭 Frame，并通过“预装差值材料”让 Frame 的剩余需求等于重建配方。
    /// </summary>
    internal static class RocketRebuildFrameUtility
    {
        /// <summary>
        /// 返回舱 -> Frame 的一次性转换入口。
        /// </summary>
        internal static bool TryConvertReturnedToFrame(Building returnedRocket, Pawn worker, out string failReason)
        {
            failReason = string.Empty;
            if (returnedRocket == null || worker == null || returnedRocket.Map == null)
            {
                failReason = "RebuildFrameConvertFailed".Translate();
                return false;
            }

            RocketRebuildCost cost = RocketRebuildCost.GetCost(returnedRocket.def.defName);
            if (cost == null)
            {
                failReason = "RebuildFrameConvertFailed".Translate();
                return false;
            }

            ThingDef rocketDef = DefDatabase<ThingDef>.GetNamedSilentFail(cost.TargetRocketDefName);
            if (rocketDef?.frameDef == null)
            {
                failReason = "RebuildFrameTargetDefMissing".Translate(cost.TargetRocketDefName);
                return false;
            }

            Frame? frame = ThingMaker.MakeThing(rocketDef.frameDef) as Frame;
            if (frame == null)
            {
                failReason = "RebuildFrameConvertFailed".Translate();
                return false;
            }

            Map map = returnedRocket.Map;
            IntVec3 pos = returnedRocket.Position;
            Rot4 rot = rocketDef.rotatable ? returnedRocket.Rotation : Rot4.North;
            CellRect existingRect = returnedRocket.OccupiedRect();
            IntVec3 spawnPos = GetMatchingPos(existingRect, pos, rot, rocketDef);

            // 先塞入“基准成本 - 重建配方”的材料，后续剩余需求交给原版 Frame 流程。
            PreloadResourcesForRecipeRemainder(frame, rocketDef, cost);
            frame.SetFactionDirect(worker.Faction ?? Faction.OfPlayer);
            returnedRocket.Destroy(DestroyMode.Vanish);
            GenSpawn.Spawn(frame, spawnPos, map, rot, WipeMode.VanishOrMoveAside);
            return true;
        }

        /// <summary>
        /// 预装差值材料，使 Frame 剩余需求精确对齐 RocketRebuildCost。
        /// </summary>
        private static void PreloadResourcesForRecipeRemainder(Frame frame, ThingDef rocketDef, RocketRebuildCost recipe)
        {
            Dictionary<ThingDef, int> remainingMap = BuildNeedMap(recipe);
            List<ThingDefCountClass> totalCosts = rocketDef.CostList;
            if (totalCosts == null)
            {
                return;
            }

            for (int i = 0; i < totalCosts.Count; i++)
            {
                ThingDefCountClass total = totalCosts[i];
                int remaining = remainingMap.TryGetValue(total.thingDef, out int need) ? need : 0;
                // 目标：remaining(最终仍需) = recipe；因此 preloaded = total - remaining。
                int preload = total.count - remaining;
                if (preload < 0)
                {
                    Log.Warning($"[DMSNF] Rebuild recipe exceeds base cost for {rocketDef.defName}:{total.thingDef.defName} ({remaining}>{total.count}), clamped.");
                    preload = 0;
                }
                if (preload > total.count)
                {
                    preload = total.count;
                }

                AddThingToFrame(frame, total.thingDef, preload);
            }

            // 配方中若出现不在原始成本表的材料，只记录警告，避免阻断流程。
            foreach (KeyValuePair<ThingDef, int> kv in remainingMap)
            {
                bool inCostList = false;
                for (int i = 0; i < totalCosts.Count; i++)
                {
                    if (totalCosts[i].thingDef == kv.Key)
                    {
                        inCostList = true;
                        break;
                    }
                }
                if (!inCostList && kv.Value > 0)
                {
                    Log.Warning($"[DMSNF] Rebuild recipe material {kv.Key.defName} is not in base cost list of {rocketDef.defName}.");
                }
            }
        }

        private static Dictionary<ThingDef, int> BuildNeedMap(RocketRebuildCost cost)
        {
            // 统一用 GetNamedSilentFail：Tungsteel/Plasfiber 等依赖模组材料缺失时静默跳过（AddNeed 过滤 null），
            // 避免 ThingDef.Named 在依赖未加载时抛 KeyNotFoundException 使重建流程崩溃。
            Dictionary<ThingDef, int> map = new Dictionary<ThingDef, int>();
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("Tungsteel"), cost.Tungsteel);
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("Steel"), cost.Steel);
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("Plasteel"), cost.Plasteel);
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("Plasfiber"), cost.Plasfiber);
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial"), cost.ComponentIndustrial);
            AddNeed(map, DefDatabase<ThingDef>.GetNamedSilentFail("ComponentSpacer"), cost.ComponentSpacer);
            return map;
        }

        private static void AddNeed(Dictionary<ThingDef, int> map, ThingDef def, int amount)
        {
            if (def == null || amount <= 0)
            {
                return;
            }
            if (map.TryGetValue(def, out int prev))
            {
                map[def] = prev + amount;
            }
            else
            {
                map.Add(def, amount);
            }
        }

        private static void AddThingToFrame(Frame frame, ThingDef def, int count)
        {
            if (frame == null || def == null || count <= 0)
            {
                return;
            }

            // 按 stackLimit 切分，避免一次性塞入非法堆叠数量。
            int remaining = count;
            while (remaining > 0)
            {
                Thing thing = ThingMaker.MakeThing(def);
                int stack = remaining > def.stackLimit ? def.stackLimit : remaining;
                thing.stackCount = stack;
                remaining -= stack;
                frame.GetDirectlyHeldThings().TryAdd(thing);
            }
        }

        private static IntVec3 GetMatchingPos(CellRect existingRect, IntVec3 cell, Rot4 rot, ThingDef thingDef)
        {
            foreach (IntVec3 pos in existingRect.Cells)
            {
                CellRect rect = GenAdj.OccupiedRect(pos, rot, thingDef.Size);
                if (rect.minX == existingRect.minX && rect.minZ == existingRect.minZ)
                {
                    return pos;
                }
            }
            return cell;
        }
    }
}
