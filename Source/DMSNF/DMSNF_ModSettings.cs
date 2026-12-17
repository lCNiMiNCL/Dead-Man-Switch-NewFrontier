using UnityEngine;
using Verse;

namespace DMSNF
{
    public class DMSNF_ModSettings : ModSettings
    {
        public const float DefaultProcurementContractScale = 1f;

        public const float DefaultMaterielAllowanceMultiplier = 1f;
        public const float MinMaterielAllowanceMultiplier = 0.1f;
        public const float SliderMinMaterielAllowanceMultiplier = 0.5f;
        public const float MaxMaterielAllowanceMultiplier = 10f;
        public const float MaterielAllowanceMultiplierStep = 0.5f;

        public const int MinMaterielRestockIntervalDays = 1;
        public const int MaxMaterielRestockIntervalDays = 30;

        public float procurementContractScale = DefaultProcurementContractScale;

        public int materielRestockIntervalDays = MaterielAllowanceTuning.DefaultRestockIntervalDays;

        public float materielAllowanceMultiplier = DefaultMaterielAllowanceMultiplier;

        /// <summary>底栏跑马灯新闻：默认开启（可在模组设置关闭）。</summary>
        public bool colonialOfficeMarqueeEnabled = true;

        public bool useDynamicDiplomaticRelations;

        /// <summary>轨道系统调试日志：默认关闭（排查"机械体不装卸/不干活"时才开）。</summary>
        public bool railDebugLogging;

        /// <summary>轨道方向叠加层：由轨道控制中心开关，默认关闭。</summary>
        public bool railOverlayEnabled;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref procurementContractScale, "procurementContractScale", DefaultProcurementContractScale);
            Scribe_Values.Look(ref materielRestockIntervalDays, "materielRestockIntervalDays", MaterielAllowanceTuning.DefaultRestockIntervalDays);
            Scribe_Values.Look(ref materielAllowanceMultiplier, "materielAllowanceMultiplier", DefaultMaterielAllowanceMultiplier);
            Scribe_Values.Look(ref colonialOfficeMarqueeEnabled, "colonialOfficeMarqueeEnabled", true);
            Scribe_Values.Look(ref useDynamicDiplomaticRelations, "useDynamicDiplomaticRelations", false);
            Scribe_Values.Look(ref railDebugLogging, "railDebugLogging", false);
            Scribe_Values.Look(ref railOverlayEnabled, "railOverlayEnabled", false);
            procurementContractScale = Mathf.Clamp(procurementContractScale, 0.5f, 3f);
            materielRestockIntervalDays = ClampRestockIntervalDays(materielRestockIntervalDays);
            materielAllowanceMultiplier = ClampAllowanceMultiplier(materielAllowanceMultiplier);
        }

        public void ResetToDefaults()
        {
            procurementContractScale = DefaultProcurementContractScale;
            materielRestockIntervalDays = MaterielAllowanceTuning.DefaultRestockIntervalDays;
            materielAllowanceMultiplier = DefaultMaterielAllowanceMultiplier;
            colonialOfficeMarqueeEnabled = true;
            useDynamicDiplomaticRelations = false;
            railDebugLogging = false;
            railOverlayEnabled = false;
        }

        internal static bool ResolveColonialOfficeMarqueeEnabled()
        {
            return DMSNF_Mod.Settings?.colonialOfficeMarqueeEnabled ?? true;
        }

        internal static bool ResolveUseDynamicDiplomaticRelations()
        {
            return DMSNF_Mod.Settings?.useDynamicDiplomaticRelations ?? false;
        }

        internal static int ClampRestockIntervalDays(int days)
        {
            return Mathf.Clamp(days, MinMaterielRestockIntervalDays, MaxMaterielRestockIntervalDays);
        }

        /// <summary>滑条档位 0.5～10（步进 0.5）；&lt;0.5 仅作读档下限保留。</summary>
        internal static float SnapAllowanceMultiplierForSlider(float raw)
        {
            raw = Mathf.Clamp(raw, SliderMinMaterielAllowanceMultiplier, MaxMaterielAllowanceMultiplier);
            float steps = Mathf.Round(raw / MaterielAllowanceMultiplierStep);
            return Mathf.Clamp(steps * MaterielAllowanceMultiplierStep, SliderMinMaterielAllowanceMultiplier, MaxMaterielAllowanceMultiplier);
        }

        internal static float ClampAllowanceMultiplier(float raw)
        {
            raw = Mathf.Clamp(raw, MinMaterielAllowanceMultiplier, MaxMaterielAllowanceMultiplier);
            if (raw >= SliderMinMaterielAllowanceMultiplier)
            {
                return SnapAllowanceMultiplierForSlider(raw);
            }

            return raw;
        }

        internal static float ResolveMaterielAllowanceMultiplier()
        {
            float raw = DMSNF_Mod.Settings?.materielAllowanceMultiplier ?? DefaultMaterielAllowanceMultiplier;
            return ClampAllowanceMultiplier(raw);
        }

        internal static int ResolveMaterielRestockIntervalDays()
        {
            int days = DMSNF_Mod.Settings?.materielRestockIntervalDays ?? MaterielAllowanceTuning.DefaultRestockIntervalDays;
            return ClampRestockIntervalDays(days);
        }
    }
}
