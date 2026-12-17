using UnityEngine;
using Verse;

namespace DMSNF
{
    public class DMSNF_Mod : Mod
    {
        public static DMSNF_ModSettings Settings = null!;

        public DMSNF_Mod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<DMSNF_ModSettings>();
        }

        public override string SettingsCategory() => "DMSNF_Mod_SettingsCategory".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.Label("DMSNF_ColonialOffice_Procurement_SettingsScale".Translate());
            Settings.procurementContractScale = listing.Slider(Settings.procurementContractScale, 0.5f, 3f);
            listing.Gap(4f);
            listing.Label("DMSNF_ColonialOffice_Procurement_SettingsScaleValue".Translate(Settings.procurementContractScale.ToString("0.0")));
            listing.Gap(16f);
            listing.Label("DMSNF_ColonialOffice_Materiel_SettingsRestockInterval".Translate());
            float intervalSlider = Settings.materielRestockIntervalDays;
            intervalSlider = listing.Slider(intervalSlider, DMSNF_ModSettings.MinMaterielRestockIntervalDays, DMSNF_ModSettings.MaxMaterielRestockIntervalDays);
            Settings.materielRestockIntervalDays = DMSNF_ModSettings.ClampRestockIntervalDays(Mathf.RoundToInt(intervalSlider));
            listing.Gap(4f);
            listing.Label("DMSNF_ColonialOffice_Materiel_SettingsRestockIntervalValue".Translate(Settings.materielRestockIntervalDays));
            listing.Gap(12f);
            listing.Label("DMSNF_ColonialOffice_Materiel_SettingsAllowanceMultiplier".Translate());
            Settings.materielAllowanceMultiplier = listing.Slider(
                Settings.materielAllowanceMultiplier,
                DMSNF_ModSettings.SliderMinMaterielAllowanceMultiplier,
                DMSNF_ModSettings.MaxMaterielAllowanceMultiplier);
            Settings.materielAllowanceMultiplier = DMSNF_ModSettings.SnapAllowanceMultiplierForSlider(Settings.materielAllowanceMultiplier);
            listing.Gap(4f);
            listing.Label("DMSNF_ColonialOffice_Materiel_SettingsAllowanceMultiplierValue".Translate(Settings.materielAllowanceMultiplier.ToString("0.0")));
            listing.Gap(12f);
            listing.CheckboxLabeled("DMSNF_Mod_Settings_ColonialOfficeMarquee".Translate(), ref Settings.colonialOfficeMarqueeEnabled);
            listing.Gap(12f);
            listing.CheckboxLabeled("DMSNF_Mod_Settings_UseDynamicDiplomaticRelations".Translate(), ref Settings.useDynamicDiplomaticRelations);
            listing.Gap(12f);
            listing.CheckboxLabeled("DMSNF_Mod_Settings_RailDebugLogging".Translate(), ref Settings.railDebugLogging);
            listing.Gap(12f);
            if (listing.ButtonText("DMSNF_Mod_Settings_ResetDefaults".Translate()))
            {
                Settings.ResetToDefaults();
            }

            listing.End();
        }
    }
}
