using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;


namespace DMSNF
{
    /// <summary>
    /// Hediff施加组件的属性配置 - 生物武器化效果
    /// </summary>
    public class CompBiologicalWeaponization : CompProperties
    {
        [Description("要施加的Hediff效果")]
        public HediffDef hediff = null!;

        [Description("作用范围（格）")]
        public float range = 1.5f;

        [Description("每秒严重度增加值")]
        public float severityPerSecond = 0.001f;

        [Description("是否影响机械单位")]
        public bool allowMechs = false;

        [Description("是否需要在同一房间")]
        public bool requireSameRoom = true;

        [Description("最大严重度限制（0表示无限制）")]
        public float maxSeverity = 0f;

        [Description("检查间隔（tick）")]
        public int checkInterval = 90;

        public CompBiologicalWeaponization()
        {
            compClass = typeof(CompBiological);
        }
    }

    /// <summary>
    /// 生物武器化组件 - 在范围内对生物施加持续Hediff效果
    /// </summary>
    public class CompBiological : ThingComp
    {
        #region 常量
        private const int DefaultTickInterval = 90;
        private const float TickIntervalSeconds = 1.5f; // 90 ticks = 1.5秒
        #endregion

        #region 属性
        private CompBiologicalWeaponization Props => (CompBiologicalWeaponization)props;

        /// <summary>获取实际的检查间隔</summary>
        private int CheckInterval => Props.checkInterval > 0 ? Props.checkInterval : DefaultTickInterval;

        /// <summary>组件是否活跃</summary>
        private bool IsActive => parent != null && parent.Spawned && parent.Map != null;
        #endregion

        #region Tick 系统
        public override void CompTick()
        {
            base.CompTick();

            if (!IsActive)
                return;

            int currentTick = Find.TickManager.TicksGame;
            if (currentTick % CheckInterval != 0)
                return;

            ProcessRangeEffects();
        }

        private void ProcessRangeEffects()
        {
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, Props.range, true))
            {
                if (!cell.InBounds(parent.Map))
                    continue;

                ProcessCellEffects(cell);
            }
        }

        private void ProcessCellEffects(IntVec3 cell)
        {
            List<Thing> things = parent.Map.thingGrid.ThingsListAtFast(cell);

            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];

                if (thing is Pawn pawn)
                {
                    ProcessPawnEffect(pawn);
                }
            }
        }

        private void ProcessPawnEffect(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned)
                return;

            if (!CanAffectPawn(pawn))
                return;

            ApplyHediffToPawn(pawn);
        }
        #endregion

        #region 效果施加逻辑
        private void ApplyHediffToPawn(Pawn pawn)
        {
            try
            {
                float intervalSeconds = CheckInterval / 60f;
                float severityToAdd = Props.severityPerSecond * intervalSeconds;

                if (severityToAdd <= 0f)
                    return;

                Hediff existingHediff = pawn.health.hediffSet.GetFirstHediffOfDef(Props.hediff);

                if (existingHediff != null)
                {
                    existingHediff.Severity += severityToAdd;
                    ApplyMaxSeverityLimit(existingHediff);
                }
                else
                {
                    Hediff newHediff = HediffMaker.MakeHediff(Props.hediff, pawn);
                    newHediff.Severity = severityToAdd;
                    ApplyMaxSeverityLimit(newHediff);
                    pawn.health.AddHediff(newHediff);
                }
            }
            catch (System.Exception ex)
            {
                Log.Error($"[DMSNF] Error applying Hediff: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void ApplyMaxSeverityLimit(Hediff hediff)
        {
            if (Props.maxSeverity > 0 && hediff.Severity > Props.maxSeverity)
            {
                hediff.Severity = Props.maxSeverity;
            }
        }
        #endregion

        #region 目标筛选逻辑
        private bool CanAffectPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead)
                return false;

            if (Props.requireSameRoom && !IsInSameRoom(pawn))
                return false;

            if (!Props.allowMechs && pawn.RaceProps.IsMechanoid)
                return false;

            return true;
        }

        private bool IsInSameRoom(Pawn pawn)
        {
            Room parentRoom = parent.GetRoom();
            Room pawnRoom = pawn.GetRoom();

            if (parentRoom == null || pawnRoom == null)
                return false;

            return parentRoom == pawnRoom;
        }
        #endregion

        #region 调试和检查信息
        public override string CompInspectStringExtra()
        {
            if (Prefs.DevMode && IsActive)
            {
                string info = "";
                info += (Props.allowMechs
                        ? "DMSNF_BioInspect_TargetAll"
                        : "DMSNF_BioInspect_TargetOrganic").Translate() + "\n";
                info += "DMSNF_BioInspect_Range".Translate(Props.range.ToString("F1")) + "\n";
                info += "DMSNF_BioInspect_Severity".Translate(Props.severityPerSecond.ToString("F4")) + "\n";
                info += "DMSNF_BioInspect_Interval".Translate(
                    CheckInterval.ToString(),
                    (CheckInterval / 60f).ToString("F1")) + "\n";

                if (Props.requireSameRoom)
                {
                    info += "DMSNF_BioInspect_SameRoom".Translate();
                }

                if (Props.maxSeverity > 0)
                {
                    info += "\n" + "DMSNF_BioInspect_MaxSeverity".Translate(Props.maxSeverity.ToString("F2"));
                }

                return info.TrimEnd();
            }

            if (IsActive)
            {
                return Props.allowMechs
                    ? "DMSNF_BioInspect_SummaryAll".Translate(Props.range.ToString("F0"))
                    : "DMSNF_BioInspect_SummaryOrganic".Translate(Props.range.ToString("F0"));
            }

            return base.CompInspectStringExtra();
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();

            if (Prefs.DevMode && IsActive)
            {
                GenDraw.DrawRadiusRing(parent.Position, Props.range);
            }
        }
        #endregion

        #region 生命周期管理
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            if (!respawningAfterLoad && Prefs.DevMode)
            {
                Log.Message($"[DMSNF] Biological weaponization comp activated: {parent.def.defName}");
            }
        }
        #endregion
    }
}
