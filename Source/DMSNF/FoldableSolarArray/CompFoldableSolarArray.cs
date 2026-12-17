using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// 可折叠太阳能帆板：通过“替换 ThingDef”实现运行时收起/展开（占地会随状态变化）。
    public class CompFoldableSolarArray : ThingComp
    {
        public CompProperties_FoldableSolarArray Props => (CompProperties_FoldableSolarArray)props;

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (var gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (parent == null || !parent.Spawned || parent.Map == null)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = Props.isFolded
                    ? "DMSNF_FoldSolar_Unfold".Translate()
                    : "DMSNF_FoldSolar_Fold".Translate(),
                defaultDesc = Props.isFolded
                    ? "DMSNF_FoldSolar_UnfoldDesc".Translate()
                    : "DMSNF_FoldSolar_FoldDesc".Translate(),
                action = TryToggle
            };
        }

        private void TryToggle()
        {
            if (parent == null || parent.Map == null)
                return;

            string targetDefName = Props.isFolded ? Props.unfoldedDefName : Props.foldedDefName;
            ThingDef targetDef = DefDatabase<ThingDef>.GetNamedSilentFail(targetDefName);
            if (targetDef == null)
            {
                Log.Error($"[DMSNF] FoldableSolarArray: target ThingDef not found: {targetDefName}");
                return;
            }

            Map map = parent.Map;
            IntVec3 pos = parent.Position;
            Rot4 rot = parent.Rotation;
            ThingDef oldDef = parent.def;
            Faction oldFaction = parent.Faction;

            ThingDef foldedDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.foldedDefName);
            ThingDef unfoldedDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.unfoldedDefName);

            // 贴墙体系下，rot 表示“面向墙”的方向；外法线方向即其反向。
            IntVec3 wallDir = GenAdj.CardinalDirections[rot.AsInt];
            IntVec3 outwardDir = -wallDir;

            int DepthAlongWallNormal(ThingDef def)
            {
                if (def == null)
                    return 1;

                // RimWorld 在 East/West 时会交换占地宽高（见 GenAdj.AdjustForRotation）。
                // 因此必须先得到“旋转后尺寸”，再按墙法线轴读取深度，避免 E/W 深度误判。
                IntVec2 rotatedSize = def.size;
                if (rot.IsHorizontal)
                    rotatedSize = new IntVec2(def.size.z, def.size.x);

                return wallDir.x != 0 ? rotatedSize.x : rotatedSize.z;
            }

            int unfoldedDepth = DepthAlongWallNormal(unfoldedDef ?? targetDef);

            // 对于贴墙建筑：anchorPos 永远表示“紧贴墙面的那一格（最内侧）”。
            // RimWorld 的 Position 是占地中心，偶数深度(如 8)不能直接用“尺寸差/2”推导，
            // 否则会出现“向内+向外同时延伸”的居中偏移问题。
            // 这里改为“从 anchor 推导 center”：centerOffset = depth / 2。
            int unfoldedCenterOffset = Math.Max(0, unfoldedDepth / 2);

            IntVec3 anchorPos = Props.isFolded ? pos : pos - outwardDir * unfoldedCenterOffset;
            IntVec3 targetPos = targetDef == unfoldedDef
                ? anchorPos + outwardDir * unfoldedCenterOffset
                : anchorPos;

            // 无论折叠还是展开，都要求当前旋转方向上确实有可挂载墙体。
            if (GenConstruct.GetWallAttachedTo(anchorPos, rot, map) == null)
            {
                Messages.Message(
                    "DMSNF_FoldSolar_NoWall".Translate(),
                    new TargetInfo(anchorPos, map),
                    MessageTypeDefOf.RejectInput);
                return;
            }

            // 记录旧建筑的生命值占比，保证“替换”后尽量保持受损程度一致。
            bool hasHpPct = parent.MaxHitPoints > 0;
            float hpPct = 0f;
            if (hasHpPct)
                hpPct = Mathf.Clamp01((float)parent.HitPoints / parent.MaxHitPoints);

            Thing newThing = ThingMaker.MakeThing(targetDef);
            if (newThing == null)
                return;

            newThing.Rotation = rot;

            // 尽量继承阵营，避免展开/收起后变成中立建筑。
            if (oldFaction != null)
            {
                try
                {
                    newThing.SetFaction(oldFaction);
                }
                catch (Exception ex)
                {
                    // 如果 SetFaction 在当前 RimWorld 版本中签名不同，这里不影响替换成功。
                    Log.Warning($"[DMSNF] FoldableSolarArray: SetFaction failed: {ex}");
                }
            }

            // 应用生命值占比（best-effort，不保证始终可用）。
            void ApplyHpPct(Thing thingToApply)
            {
                if (!hasHpPct || thingToApply == null || thingToApply.MaxHitPoints <= 0)
                    return;

                try
                {
                    thingToApply.HitPoints = Mathf.RoundToInt(thingToApply.MaxHitPoints * hpPct);
                }
                catch (Exception ex)
                {
                    Log.Warning($"[DMSNF] FoldableSolarArray: applying HitPoints failed: {ex}");
                }
            }

            bool TryPlaceDirectAtTargetCell(Thing thingToPlace)
            {
                // 关键点：禁止 Near 搜索，避免“展开后跑到别的格子”（位置漂移）。
                // 同时回滚也使用 Direct 原格放置，避免进一步产生漂移。
                return GenPlace.TryPlaceThing(
                    thingToPlace,
                    targetPos,
                    map,
                    ThingPlaceMode.Direct,
                    null,
                    (IntVec3 c) => c == targetPos,
                    rot
                );
            }

            // Phase A: 先移除旧建筑，释放展开/收起需要的占地。
            parent.Destroy(DestroyMode.Vanish);

            bool placed = TryPlaceDirectAtTargetCell(newThing);
            if (placed)
            {
                ApplyHpPct(newThing);
                return;
            }

            // Phase B: 放置失败，回滚旧建筑，并校验回滚是否成功，避免玩家丢建筑。
            newThing.Destroy(DestroyMode.Vanish);

            Thing restoreThing = ThingMaker.MakeThing(oldDef);
            bool restored = false;
            if (restoreThing != null)
            {
                restoreThing.Rotation = rot;

                if (oldFaction != null)
                {
                    try
                    {
                        restoreThing.SetFaction(oldFaction);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"[DMSNF] FoldableSolarArray: restore SetFaction failed: {ex}");
                    }
                }

                ApplyHpPct(restoreThing);
                restored = GenPlace.TryPlaceThing(
                    restoreThing,
                    pos,
                    map,
                    ThingPlaceMode.Direct,
                    null,
                    (IntVec3 c) => c == pos,
                    rot
                );
            }

            // restored 理论上应该总是 true（因为我们刚移除旧建筑后才尝试放新建筑）。
            string msg = restored
                ? "DMSNF_FoldSolar_CellBlocked".Translate()
                : "DMSNF_FoldSolar_RollbackFailed".Translate();
            Messages.Message(
                msg,
                new TargetInfo(targetPos, map),
                MessageTypeDefOf.RejectInput);
        }
    }
}

