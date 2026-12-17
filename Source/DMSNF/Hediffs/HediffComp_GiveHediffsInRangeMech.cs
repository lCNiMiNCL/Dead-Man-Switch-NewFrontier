using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class HediffComp_GiveHediffsInRangeMech : HediffComp
    {
        private Mote mote = null!;

        public HediffCompProperties_GiveHediffsInRange Props => (HediffCompProperties_GiveHediffsInRange)props;

        public override void CompPostTick(ref float severityAdjustment)
        {
            if (!parent.pawn.Awake() || parent.pawn.health == null || parent.pawn.health.InPainShock || !parent.pawn.Spawned)
            {
                return;
            }
            if (!Props.hideMoteWhenNotDrafted || parent.pawn.Drafted)
            {
                if (Props.mote != null && (mote == null || mote.Destroyed))
                {
                    mote = MoteMaker.MakeAttachedOverlay(parent.pawn, Props.mote, Vector3.zero);
                }
                if (mote != null)
                {
                    mote.Maintain();
                }
            }
            // 直接复用 MapPawns 已缓存的集合，避免敌对分支每 tick Where().ToList() 分配新 List。
            IReadOnlyList<Pawn> pawns;
            if (Props.onlyPawnsInSameFaction && parent.pawn.Faction != null)
            {
                pawns = parent.pawn.Map.mapPawns.SpawnedPawnsInFaction(parent.pawn.Faction);
            }
            else
            {
                pawns = parent.pawn.Map.mapPawns.AllPawnsSpawned;
            }
            foreach (Pawn item in pawns)
            {
                if (item.Dead || item.health == null || item == parent.pawn || !(item.Position.DistanceTo(parent.pawn.Position) <= Props.range) || !Props.targetingParameters.CanTarget(item))
                {
                    continue;
                }
                // 敌对过滤仅作用于非 same-faction 分支（与原逻辑一致）。
                if (!Props.onlyPawnsInSameFaction && (item.Faction == null || !item.Faction.HostileTo(Faction.OfPlayer)))
                {
                    continue;
                }
                Hediff hediff = item.health.hediffSet.GetFirstHediffOfDef(Props.hediff);
                if (hediff == null)
                {
                    hediff = item.health.AddHediff(Props.hediff, item.health.hediffSet.GetBrain());
                    hediff.Severity = Props.initialSeverity;
                    HediffComp_Link hediffComp_Link = hediff.TryGetComp<HediffComp_Link>();
                    if (hediffComp_Link != null)
                    {
                        hediffComp_Link.drawConnection = true;
                        hediffComp_Link.other = parent.pawn;
                    }
                }
                HediffComp_Disappears hediffComp_Disappears = hediff.TryGetComp<HediffComp_Disappears>();
                if (hediffComp_Disappears == null)
                {
                    Log.Error("HediffComp_GiveHediffsInRange has a hediff in props which does not have a HediffComp_Disappears");
                }
                else
                {
                    hediffComp_Disappears.ticksToDisappear = 5;
                }
            }
        }
    }
}
