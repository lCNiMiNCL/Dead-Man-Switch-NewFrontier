using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 试车台窗口：一次只显示一个状态。
    /// 选择试车类型 → 设定工质 → 等待加注 → 待点火 → 试车中。
    /// 窗口里只有标签、数值和按钮；说明文字只占左上角一行。
    /// </summary>
    public sealed class Dialog_EngineTestStand : Window
    {
        private enum Step
        {
            ChooseType,
            SetCharge,
            Loading,
            Ready,
            Running
        }

        private readonly Comp_AerospaceFacility comp;
        private AerospaceActivityDef? selected;
        private float charge = 1f;

        /// <summary>活动行的悬停动画进度（0=常态，1=鼠标压在上面）；按 Def 记，进出不闪。</summary>
        private readonly Dictionary<AerospaceActivityDef, float> hoverAnim =
            new Dictionary<AerospaceActivityDef, float>();

        private const float Pad = 16f;
        private const float RowHeight = 46f;
        private const float RowGap = 2f;
        private const float ButtonHeight = 30f;
        private const float ButtonWidth = 96f;

        public Dialog_EngineTestStand(Comp_AerospaceFacility comp)
        {
            this.comp = comp;
            selected = comp.StagedActivity;
            charge = comp.IsStaged ? comp.StagedCharge : 1f;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(520f, 310f);

        private Step CurrentStep
        {
            get
            {
                if (comp.IsRunning)
                {
                    return Step.Running;
                }

                if (comp.IsStaged)
                {
                    return comp.IsFullyLoaded ? Step.Ready : Step.Loading;
                }

                return selected == null ? Step.ChooseType : Step.SetCharge;
            }
        }

        private CompProperties_AerospaceFacility Props => comp.FacilityProps;

        public override void DoWindowContents(Rect inRect)
        {
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            try
            {
                Rect inner = inRect.ContractedBy(Pad);
                Step step = CurrentStep;

                DrawHeader(inner, step);

                float top = inner.y + 48f;
                switch (step)
                {
                    case Step.ChooseType:
                        DrawChooseType(inner, top);
                        break;
                    case Step.SetCharge:
                        DrawSetCharge(inner, top);
                        break;
                    case Step.Loading:
                        DrawLoading(inner, top);
                        break;
                    case Step.Ready:
                        DrawReady(inner, top);
                        break;
                    default:
                        DrawRunning(inner, top);
                        break;
                }
            }
            finally
            {
                Text.Font = previousFont;
                Text.Anchor = previousAnchor;
                GUI.color = Color.white;
            }
        }

        // ---------------------------------------------------------------- 头部

        private void DrawHeader(Rect inner, Step step)
        {
            string title = step == Step.ChooseType
                ? "DMSNF_EngineTestStand_Title".Translate().ToString()
                : (comp.StagedActivity ?? comp.ActiveActivity ?? selected)?.LabelCap.ToString()
                  ?? "DMSNF_EngineTestStand_Title".Translate().ToString();

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, inner.y, inner.width - 28f, 24f),
                title,
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, inner.y + 26f, inner.width - 28f, 16f),
                HintFor(step),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny);
        }

        private static string HintFor(Step step)
        {
            switch (step)
            {
                case Step.ChooseType:
                    return "DMSNF_EngineTestStand_HintChoose".Translate().ToString();
                case Step.SetCharge:
                    return "DMSNF_EngineTestStand_HintCharge".Translate().ToString();
                case Step.Loading:
                    return "DMSNF_EngineTestStand_HintLoading".Translate().ToString();
                case Step.Ready:
                    return "DMSNF_EngineTestStand_HintReady".Translate().ToString();
                default:
                    return "DMSNF_EngineTestStand_HintRunning".Translate().ToString();
            }
        }

        // ---------------------------------------------------------------- 选择试车类型

        private void DrawChooseType(Rect inner, float top)
        {
            List<AerospaceActivityDef> activities = new List<AerospaceActivityDef>();
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (comp.CanHost(activity))
                {
                    activities.Add(activity);
                }
            }

            float y = top;
            foreach (AerospaceActivityDef activity in activities)
            {
                Rect row = new Rect(inner.x, y, inner.width, RowHeight);
                bool finished = activity.researchPrerequisite == null
                    || activity.researchPrerequisite.IsFinished;

                // 悬停动效：背景、描边、左侧竖条一起插值，让鼠标指到哪一行一眼可见。
                bool over = finished && Mouse.IsOver(row);
                float hover = Mathf.MoveTowards(
                    hoverAnim.TryGetValue(activity, out float previous) ? previous : 0f,
                    over ? 1f : 0f,
                    Time.deltaTime * 8f);
                hoverAnim[activity] = hover;

                ColonialOfficeUIUtility.DrawBoxSolid(
                    row,
                    Color.Lerp(
                        finished ? ColonialOfficeUIUtility.SpecPanelBg : ColonialOfficeUIUtility.ColWindowBg,
                        ColonialOfficeUIUtility.SpecPanelBgHighlight,
                        hover));
                ColonialOfficeUIUtility.SetGuiColor(Color.Lerp(
                    ColonialOfficeUIUtility.SpecDivider,
                    ColonialOfficeUIUtility.SpecWarmCopper,
                    hover));
                Widgets.DrawBox(row, 1, null);
                ColonialOfficeUIUtility.SetGuiColor(Color.white);

                if (hover > 0.01f)
                {
                    ColonialOfficeUIUtility.DrawBoxSolid(
                        new Rect(row.x, row.y, 3f * hover, row.height),
                        ColonialOfficeUIUtility.SpecWarmCopper);
                }

                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(row.x + 12f, row.y + 6f, row.width - 140f, 20f),
                    activity.LabelCap,
                    finished ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Small);

                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(row.x + 12f, row.y + 25f, row.width - 140f, 16f),
                    "DMSNF_EngineTestStand_Meta".Translate(
                        activity.researchPrerequisite?.LabelCap ?? string.Empty,
                        FuelAt(activity, Props.minCharge),
                        FuelAt(activity, Props.maxCharge)),
                    finished ? ColonialOfficeUIUtility.SpecTextMutedBlue : ColonialOfficeUIUtility.SpecDisabledBg,
                    GameFont.Tiny);

                if (!finished)
                {
                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(row.xMax - 132f, row.y, 120f, row.height),
                        "DMSNF_EngineTestStand_NotResearched".Translate(),
                        ColonialOfficeUIUtility.SpecDisabledBg,
                        GameFont.Tiny,
                        TextAnchor.MiddleRight);
                }

                if (finished && Widgets.ButtonInvisible(row))
                {
                    selected = activity;
                    charge = 1f;
                }

                y += RowHeight + RowGap;
            }
        }

        // ---------------------------------------------------------------- 设定工质

        private void DrawSetCharge(Rect inner, float top)
        {
            AerospaceActivityDef activity = selected!;
            int minFuel = FuelAt(activity, Props.minCharge);
            int maxFuel = FuelAt(activity, Props.maxCharge);

            DrawQuantityLine(inner, top, FuelAt(activity, charge), maxFuel, charge);
            DrawBand(new Rect(inner.x, top + 24f, inner.width, 14f), true);
            DrawScale(inner, top + 44f, activity);

            Rect cells = new Rect(inner.x, top + 62f, inner.width, 34f);
            DrawReadout(cells, activity, charge);
            DrawFixtureLine(inner, top + 100f, activity, false);

            float buttonY = inner.yMax - ButtonHeight - 8f;
            if (DrawButton(new Rect(inner.x, buttonY, ButtonWidth, ButtonHeight),
                    "DMSNF_EngineTestStand_Back".Translate(), true,
                    ColonialOfficeUIUtility.SpecBarBg, ColonialOfficeUIUtility.SpecPanelBgHighlight))
            {
                selected = null;
                charge = 1f;
            }

            if (DrawButton(new Rect(inner.xMax - ButtonWidth, buttonY, ButtonWidth, ButtonHeight),
                    "DMSNF_EngineTestStand_Confirm".Translate(), true,
                    ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecMilitaryButtonHover))
            {
                if (!comp.TryStage(activity, charge, out string? reason) && !reason.NullOrEmpty())
                {
                    Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                }
            }
        }

        // ---------------------------------------------------------------- 等待加注

        private void DrawLoading(Rect inner, float top)
        {
            int required = comp.RequiredFuel;
            int loaded = comp.LoadedFuel;
            // 进度按「工质 / 钢 / 零部件」里最慢的一项算，别让 200 工质加满了但整备件没搬完时显示 100%。
            float progress = comp.LoadProgress01;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top, 60f, 20f),
                "DMSNF_EngineTestStand_Fuel".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x + 36f, top - 2f, 160f, 24f),
                "DMSNF_EngineTestStand_Loaded".Translate(loaded, required),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.xMax - 60f, top, 60f, 20f),
                progress.ToStringPercent(),
                ColonialOfficeUIUtility.SpecWarmCopper,
                GameFont.Small,
                TextAnchor.MiddleRight);

            Rect bar = new Rect(inner.x, top + 26f, inner.width, 10f);
            ColonialOfficeUIUtility.DrawBoxSolid(bar, ColonialOfficeUIUtility.SpecBarBg);
            ColonialOfficeUIUtility.DrawBoxSolid(
                new Rect(bar.x, bar.y, bar.width * progress, bar.height),
                ColonialOfficeUIUtility.SpecMilitaryButton);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top + 46f, inner.width, 16f),
                "DMSNF_EngineTestStand_InStock".Translate(CountFuelInStock()),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny);

            AerospaceActivityDef? staged = comp.StagedActivity;
            if (staged != null)
            {
                DrawFixtureLine(inner, top + 66f, staged, true);
            }

            float buttonY = inner.yMax - ButtonHeight - 8f;
            if (DrawButton(new Rect(inner.x, buttonY, ButtonWidth + 14f, ButtonHeight),
                    "DMSNF_EngineTestStand_CancelPrepare".Translate(), true,
                    ColonialOfficeUIUtility.SpecBarBg, ColonialOfficeUIUtility.SpecPanelBgHighlight))
            {
                comp.CancelStaging();
                selected = null;
            }
        }

        // ---------------------------------------------------------------- 待点火

        private void DrawReady(Rect inner, float top)
        {
            AerospaceActivityDef activity = comp.StagedActivity!;
            int required = comp.RequiredFuel;

            DrawQuantityLine(inner, top, required, required, comp.StagedCharge);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.xMax - 120f, top, 120f, 20f),
                "DMSNF_EngineTestStand_Ready".Translate(),
                ColonialOfficeUIUtility.SpecStatusGreen,
                GameFont.Small,
                TextAnchor.MiddleRight);

            DrawBand(new Rect(inner.x, top + 24f, inner.width, 14f), false);
            DrawReadout(new Rect(inner.x, top + 62f, inner.width, 34f), activity, comp.StagedCharge);
            DrawFixtureLine(inner, top + 100f, activity, true);

            float buttonY = inner.yMax - ButtonHeight - 8f;
            if (DrawButton(new Rect(inner.x, buttonY, ButtonWidth + 14f, ButtonHeight),
                    "DMSNF_EngineTestStand_CancelPrepare".Translate(), true,
                    ColonialOfficeUIUtility.SpecBarBg, ColonialOfficeUIUtility.SpecPanelBgHighlight))
            {
                comp.CancelStaging();
                selected = null;
            }
        }

        // ---------------------------------------------------------------- 试车中

        private void DrawRunning(Rect inner, float top)
        {
            AerospaceActivityDef activity = comp.ActiveActivity!;
            float progress = comp.Progress01;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top, 60f, 20f),
                "DMSNF_EngineTestStand_Progress".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x + 36f, top - 2f, 120f, 24f),
                progress.ToStringPercent(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.xMax - 120f, top, 120f, 20f),
                "DMSNF_EngineTestStand_Remaining".Translate(
                    Mathf.RoundToInt(comp.WorkLeft).ToStringTicksToPeriod()),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleRight);

            Rect bar = new Rect(inner.x, top + 26f, inner.width, 10f);
            ColonialOfficeUIUtility.DrawBoxSolid(bar, ColonialOfficeUIUtility.SpecBarBg);
            ColonialOfficeUIUtility.DrawBoxSolid(
                new Rect(bar.x, bar.y, bar.width * progress, bar.height),
                ColonialOfficeUIUtility.SpecMilitaryButton);

            DrawReadout(new Rect(inner.x, top + 62f, inner.width, 34f), activity, comp.StagedCharge);

            float buttonY = inner.yMax - ButtonHeight - 8f;
            if (DrawButton(new Rect(inner.x, buttonY, ButtonWidth + 14f, ButtonHeight),
                    "DMSNF_EngineTestStand_CancelTest".Translate(), true,
                    ColonialOfficeUIUtility.SpecBarBg, ColonialOfficeUIUtility.SpecPanelBgHighlight))
            {
                comp.Cancel();
            }
        }

        // ---------------------------------------------------------------- 组件

        private void DrawQuantityLine(Rect inner, float top, int fuel, int maxFuel, float chargeValue)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top, 40f, 20f),
                "DMSNF_EngineTestStand_Fuel".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x + 36f, top - 2f, 200f, 24f),
                "DMSNF_EngineTestStand_Loaded".Translate(fuel, maxFuel),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.xMax - 90f, top - 2f, 90f, 24f),
                "DMSNF_EngineTestStand_Charge".Translate(chargeValue.ToString("0.00")),
                ColonialOfficeUIUtility.SpecWarmCopper,
                GameFont.Small,
                TextAnchor.MiddleRight);
        }

        private void DrawBand(Rect rect, bool interactive)
        {
            float min = Props.minCharge;
            float max = Props.maxCharge;
            float seg = rect.width / 3f;

            ColonialOfficeUIUtility.DrawBoxSolid(new Rect(rect.x, rect.y, seg, rect.height),
                ColonialOfficeUIUtility.SpecStatusGreen);
            ColonialOfficeUIUtility.DrawBoxSolid(new Rect(rect.x + seg, rect.y, seg, rect.height),
                ColonialOfficeUIUtility.SpecAmber);
            ColonialOfficeUIUtility.DrawBoxSolid(new Rect(rect.x + 2f * seg, rect.y, rect.width - 2f * seg, rect.height),
                ColonialOfficeUIUtility.SpecDanger);

            float p = Mathf.Clamp01(Mathf.InverseLerp(min, max, charge));
            Rect handle = new Rect(rect.x + rect.width * p - 3f, rect.y - 4f, 6f, rect.height + 8f);
            ColonialOfficeUIUtility.DrawBoxSolid(handle, ColonialOfficeUIUtility.SpecWarmWhite);

            if (!interactive || Event.current == null || Event.current.button != 0)
            {
                return;
            }

            if (Event.current.type != EventType.MouseDown && Event.current.type != EventType.MouseDrag)
            {
                return;
            }

            if (!Mouse.IsOver(rect.ExpandedBy(6f)))
            {
                return;
            }

            float t = Mathf.Clamp01((Event.current.mousePosition.x - rect.x) / rect.width);
            charge = EngineTestAccidentMath.SnapCharge(
                Mathf.Lerp(min, max, t), min, max, Props.chargeStep);
            Event.current.Use();
        }

        private void DrawScale(Rect inner, float top, AerospaceActivityDef activity)
        {
            int baseData = Mathf.RoundToInt(activity.firstCompletionData);
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top, 80f, 14f),
                DataAt(activity, Props.minCharge).ToString("0"),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x + inner.width * 0.33f - 40f, top, 80f, 14f),
                DataAt(activity, 1f).ToString("0"),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleCenter);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x + inner.width * 0.66f - 40f, top, 80f, 14f),
                DataAt(activity, 1.5f).ToString("0"),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleCenter);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.xMax - 120f, top, 120f, 14f),
                "DMSNF_EngineTestStand_DataCap".Translate(DataAt(activity, Props.maxCharge).ToString("0")),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleRight);
        }

        private void DrawReadout(Rect area, AerospaceActivityDef activity, float chargeValue)
        {
            float cellWidth = area.width / 4f;
            DrawCell(new Rect(area.x, area.y, cellWidth, area.height),
                "DMSNF_EngineTestStand_ExpectedData".Translate(),
                DataAt(activity, chargeValue).ToString("0"),
                ColonialOfficeUIUtility.SpecTextTitle);

            DrawCell(new Rect(area.x + cellWidth, area.y, cellWidth, area.height),
                "DMSNF_EngineTestStand_Fire".Translate(),
                EngineTestAccidentMath.FireChance(chargeValue).ToStringPercent(),
                ColonialOfficeUIUtility.SpecAmber);

            DrawCell(new Rect(area.x + cellWidth * 2f, area.y, cellWidth, area.height),
                "DMSNF_EngineTestStand_Explosion".Translate(),
                EngineTestAccidentMath.ExplosionChance(chargeValue).ToStringPercent(),
                ColonialOfficeUIUtility.SpecDanger);

            DrawCell(new Rect(area.x + cellWidth * 3f, area.y, cellWidth, area.height),
                "DMSNF_EngineTestStand_Separation".Translate(),
                EngineTestAccidentMath.SeparationChance(chargeValue).ToStringPercent(),
                ColonialOfficeUIUtility.SpecDisabledBg);
        }

        /// <summary>
        /// 整备耗材一行：选类型/设工质时显示需求（×N），加注中和待点火时显示已搬进台体的数量 / 需求。
        /// 物品名一律取 Def 的 label（钢铁 / 零部件），不在文案里写简称。
        /// 不写解释性小字；搬齐的那一格用正常色，没搬齐用次要色。
        /// </summary>
        private void DrawFixtureLine(Rect inner, float top, AerospaceActivityDef activity, bool withProgress)
        {
            int steel = activity.steelCost;
            int components = activity.componentCost;
            if (steel <= 0 && components <= 0)
            {
                return;
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, top, 60f, 20f),
                "DMSNF_EngineTestStand_Fixture".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);

            if (steel > 0)
            {
                bool done = withProgress && comp.LoadedSteel >= comp.RequiredSteel;
                string text = withProgress
                    ? "DMSNF_EngineTestStand_FixtureItemLoad".Translate(
                        ThingDefOf.Steel.LabelCap, comp.LoadedSteel, comp.RequiredSteel)
                    : "DMSNF_EngineTestStand_FixtureItemNeed".Translate(
                        ThingDefOf.Steel.LabelCap, steel);
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(inner.x + 36f, top, 180f, 20f),
                    text,
                    done ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Small,
                    TextAnchor.MiddleLeft);
            }

            if (components > 0)
            {
                bool done = withProgress && comp.LoadedComponents >= comp.RequiredComponents;
                string text = withProgress
                    ? "DMSNF_EngineTestStand_FixtureItemLoad".Translate(
                        ThingDefOf.ComponentIndustrial.LabelCap, comp.LoadedComponents, comp.RequiredComponents)
                    : "DMSNF_EngineTestStand_FixtureItemNeed".Translate(
                        ThingDefOf.ComponentIndustrial.LabelCap, components);
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(inner.x + 216f, top, 220f, 20f),
                    text,
                    done ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Small,
                    TextAnchor.MiddleLeft);
            }
        }

        private static void DrawCell(Rect rect, string label, string value, Color color)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y, rect.width, 14f),
                label,
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y + 14f, rect.width, 20f),
                value,
                color,
                GameFont.Small);
        }

        private static bool DrawButton(Rect rect, string label, bool enabled, Color normal, Color hover)
        {
            return ColonialOfficeUIUtility.DrawTintedActionButton(
                rect, label, enabled, normal, hover);
        }

        private float DataAt(AerospaceActivityDef activity, float chargeValue)
        {
            int prior = AerospaceProgramUtility.GetCompletionCount(activity);
            float baseReward = AerospaceProgramMath.CalculateCompletionReward(
                activity.firstCompletionData,
                activity.repeatDataMultiplier,
                prior);
            return baseReward * chargeValue;
        }

        private int FuelAt(AerospaceActivityDef activity, float chargeValue)
        {
            return AerospaceProgramRules.RequiredFuel(activity.fuelCost, chargeValue);
        }

        private int CountFuelInStock()
        {
            ThingDef? fuelDef = Props.fuelDef;
            Map? map = comp.parent?.Map;
            if (fuelDef == null || map == null)
            {
                return 0;
            }

            int total = 0;
            foreach (Thing thing in map.listerThings.ThingsOfDef(fuelDef))
            {
                if (thing.Spawned && !thing.IsForbidden(Faction.OfPlayer))
                {
                    total += thing.stackCount;
                }
            }

            return total;
        }
    }
}
