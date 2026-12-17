// =============================================================
// 道岔配置界面
// =============================================================
/// <summary>
/// 道岔的两扇窗口：出口/判据配置本体，以及它的货物清单（原版过滤器界面）。
/// </summary>
using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 道岔配置：上半是判据参数（电量阈值 / 货物清单 / 编号比较值，随这台道岔的判据种类变），
    /// 下半是三个出口——**每个出口一行，行标是它的语义**（"电量低于设定值" / "清单内" / "编号更小"…），
    /// 右侧一个五段选择器选方向（北 / 东 / 南 / 西 / 空）。
    ///
    /// **判据输出号（0 / 1 / 2）不出现在界面上**：那是指令协议与存档格式里的内部编号
    /// （见 <see cref="RailSwitchMath"/>），玩家只需要认语义和方向。行与输出号的对应关系靠
    /// <see cref="CompRailBranch.OutputHint"/> 表达，不靠数字。
    ///
    /// 出口一按就写回地图指令网格的分岔层（<see cref="CompRailBranch.SetSlot"/>），
    /// 没有"确定/取消"——和收料仓的过滤面板一样是即时生效。
    /// 外观走 <see cref="ColonialOfficeUIUtility"/>（仓库唯一规范色板，见 Docs/ColonialOffice.md §2.5.2）。
    /// </summary>
    public class Dialog_RailSwitch : Window
    {
        private const float DialogWidth = 620f;
        private const float Pad = 12f;
        private const float ParamLabelWidth = 260f;
        private const float FieldWidth = 78f;
        private const float FieldHeight = 26f;
        private const float StepButtonSize = 24f;
        private const float ParamRowHeight = 30f;
        private const float SegmentedHeight = 26f;
        private const float ExitRowGap = 6f;
        private const float ExitLabelWidth = 300f;
        private const float ExitLabelGap = 8f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 28f;
        private const float PresetRowHeight = 28f;
        private const float PresetRowGap = 6f;
        private const float PresetButtonWidth = 160f;

        /// <summary>
        /// 五段选择器里"空"那一段的下标。前四段正好是 North/East/South/West——
        /// <see cref="RailDirection"/> 的枚举值就是 Rot4 的序号，所以不需要翻译表。
        /// </summary>
        private const int EmptySegmentIndex = (int)RailDirection.West + 1;

        private readonly CompRailBranch comp;
        private readonly string[] directionLabels;
        private string energyBuffer;
        private string unitIdBuffer;

        public Dialog_RailSwitch(CompRailBranch comp)
        {
            this.comp = comp;
            energyBuffer = comp.energyThresholdPercent.ToString("0.#");
            unitIdBuffer = comp.unitIdThreshold.ToString();

            // 五段：北 / 东 / 南 / 西 / 空（显示名走既有的方向键，与地图方位一致）
            directionLabels = new string[EmptySegmentIndex + 1];
            for (int i = 0; i < EmptySegmentIndex; i++)
            {
                directionLabels[i] = CompRailBranch.DirectionLabel((RailDirection)i);
            }

            directionLabels[EmptySegmentIndex] = CompRailBranch.DirectionLabel(null);

            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        /// <summary>
        /// 高度由内容算出来，不再手数坐标（旧版写死 470，而下半有 100 多像素空白）。
        /// 这里只用 <see cref="Text.LineHeightOf"/>——纯查表，不依赖 GUI 上下文、也不改全局 <c>Text.Font</c>，
        /// 所以能在 <see cref="InitialSize"/> 里安全地读。
        /// 唯一会换行的是底部提示：它被 <c>MeasureBriefDescriptionHeight</c> 封顶 3 行，这里按 3 行上限预留
        /// （实际行数更少时只是底部多几像素，不会装不下）。
        ///
        /// **每一项都必须与 <see cref="DoWindowContents"/> 里的推进量逐条对应**，尤其出口行：
        /// 绘制那边每行都推进"行高 + 行距"（含最后一行），所以这里也得按 3 个整间距算，不能少一个。
        /// </summary>
        public override Vector2 InitialSize => new Vector2(DialogWidth, MeasureContentHeight() + (2f * Pad) + (2f * Margin));

        private float MeasureContentHeight()
        {
            float height = Text.LineHeightOf(GameFont.Medium) + 8f;   // 标题
            height += Text.LineHeightOf(GameFont.Small) + 10f;        // 判据行
            height += PresetRowHeight + PresetRowGap;                 // 预设行
            height += ParamRowHeight + 2f;                            // 参数行
            height += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
            height += Text.LineHeightOf(GameFont.Tiny) + ExitRowGap;   // "出口"小标题
            height += (RailBranch.SlotCount * (SegmentedHeight + ExitRowGap)) + 2f;
            height += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
            height += (FallbackHintMaxLines * Text.LineHeightOf(GameFont.Tiny)) + FallbackHintGap;
            height += ButtonHeight;
            return height;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont savedFont = Text.Font;
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            DrawTitleAndCondition(inner, ref y);
            DrawPresetRow(new Rect(inner.x, y, inner.width, PresetRowHeight));
            y += PresetRowHeight + PresetRowGap;
            DrawParameter(new Rect(inner.x, y, inner.width, ParamRowHeight));
            y += ParamRowHeight + 2f;

            ColonialOfficeUIUtility.AdvanceDecorativeDivider(inner, ref y);

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Tiny)),
                "DMSNF_RailSwitch_Exits".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Tiny) + ExitRowGap;

            for (int i = 0; i < RailBranch.SlotCount; i++)
            {
                DrawExitRow(new Rect(inner.x, y, inner.width, SegmentedHeight), i);
                y += SegmentedHeight + ExitRowGap;
            }

            y += 2f;
            ColonialOfficeUIUtility.AdvanceDecorativeDivider(inner, ref y);

            ColonialOfficeUIUtility.DrawBriefDescription(
                inner, ref y, "DMSNF_RailSwitch_FallbackHint".Translate(), GameFont.Tiny, FallbackHintGap);

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.xMax - ButtonWidth, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailSwitch_Close".Translate(),
                enabled: true))
            {
                Close();
            }

            Text.Font = savedFont;
        }

        /// <summary>提示段与"关闭"按钮之间的间距（绘制与测量共用，避免两处各写一个数）。</summary>
        private const float FallbackHintGap = 12f;

        /// <summary>提示段最多占几行——与 <c>ColonialOfficeUIUtility.MissionBriefDescMaxLines</c> 对齐。</summary>
        private const float FallbackHintMaxLines = 3f;

        private void DrawTitleAndCondition(Rect inner, ref float y)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_RailSwitch_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + 8f;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Small)),
                "DMSNF_RailSwitch_ConditionLabel".Translate(comp.ConditionLabel()),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Small) + 10f;
        }

        private void DrawPresetRow(Rect row)
        {
            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(row.x, row.y, PresetButtonWidth, row.height),
                "DMSNF_RailSwitch_Preset".Translate(),
                enabled: true))
            {
                OpenPresetMenu();
            }
        }

        private void OpenPresetMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("DMSNF_RailSwitch_AllStraight".Translate(), ApplyAllStraight)
            };

            for (int slot = 0; slot < RailBranch.SlotCount; slot++)
            {
                string prefix = comp.OutputHint(slot);
                for (int i = 0; i < EmptySegmentIndex; i++)
                {
                    RailDirection direction = (RailDirection)i;
                    int capturedSlot = slot;
                    RailDirection capturedDirection = direction;
                    options.Add(new FloatMenuOption(
                        prefix + " → " + CompRailBranch.DirectionLabel(direction),
                        () => ApplyPreset(capturedSlot, capturedDirection)));
                }
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ApplyAllStraight()
        {
            for (int i = 0; i < RailBranch.SlotCount; i++)
            {
                comp.SetSlot(i, null);
            }
        }

        private void ApplyPreset(int slot, RailDirection direction)
        {
            for (int i = 0; i < RailBranch.SlotCount; i++)
            {
                comp.SetSlot(i, i == slot ? direction : (RailDirection?)null);
            }
        }

        private void DrawParameter(Rect rect)
        {
            if (comp.IsEnergyCondition)
            {
                DrawEnergyThreshold(rect);
                return;
            }

            if (comp.IsUnitIdCondition)
            {
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(rect.x, rect.y, ParamLabelWidth, rect.height),
                    "DMSNF_RailSwitch_UnitIdThreshold".Translate(),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Small,
                    TextAnchor.MiddleLeft);

                const int minValue = -999999;
                const int maxValue = 999999;

                float stepY = rect.y + ((rect.height - StepButtonSize) * 0.5f);
                Rect minusRect = new Rect(rect.x + ParamLabelWidth, stepY, StepButtonSize, StepButtonSize);
                Rect fieldRect = new Rect(minusRect.xMax + 4f, rect.y + ((rect.height - FieldHeight) * 0.5f), FieldWidth, FieldHeight);
                Rect plusRect = new Rect(fieldRect.xMax + 4f, stepY, StepButtonSize, StepButtonSize);

                int value = comp.unitIdThreshold;
                int step = RailStepUtility.DeltaFromModifiers();

                if (ColonialOfficeUIUtility.DrawSmallStepButton(minusRect, "−", value > minValue))
                {
                    value = Mathf.Max(minValue, value - step);
                    unitIdBuffer = value.ToString();
                }

                Widgets.TextFieldNumeric(fieldRect, ref value, ref unitIdBuffer, minValue, maxValue);
                comp.unitIdThreshold = value;

                if (ColonialOfficeUIUtility.DrawSmallStepButton(plusRect, "+", value < maxValue))
                {
                    value = Mathf.Min(maxValue, value + step);
                    unitIdBuffer = value.ToString();
                    comp.unitIdThreshold = value;
                }

                return;
            }

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(rect.x, rect.y, ParamLabelWidth, ParamRowHeight),
                "DMSNF_RailSwitch_EditFilter".Translate(comp.ItemFilter.AllowedDefCount),
                enabled: true))
            {
                Find.WindowStack.Add(new Dialog_RailSwitchFilter(comp));
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x + ParamLabelWidth + 8f, rect.y, rect.width - ParamLabelWidth - 8f, rect.height),
                "DMSNF_RailSwitch_FilterHint".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// 电量阈值（0–100）：阈值只有一百档，± 步进比手输顺手，所以给一对步进按钮；
        /// 输入框仍保留——要一步跳到某个值时光点步进到不了。步长走 <see cref="RailStepUtility"/>。
        /// 到两端就把对应的按钮置灰（与 ColonialOffice 各页面的 ± 习惯一致）。
        /// </summary>
        private void DrawEnergyThreshold(Rect rect)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y, ParamLabelWidth, rect.height),
                "DMSNF_RailSwitch_EnergyThreshold".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            float stepY = rect.y + ((rect.height - StepButtonSize) * 0.5f);
            Rect minusRect = new Rect(rect.x + ParamLabelWidth, stepY, StepButtonSize, StepButtonSize);
            Rect fieldRect = new Rect(minusRect.xMax + 4f, rect.y + ((rect.height - FieldHeight) * 0.5f), FieldWidth, FieldHeight);
            Rect plusRect = new Rect(fieldRect.xMax + 4f, stepY, StepButtonSize, StepButtonSize);

            if (ColonialOfficeUIUtility.DrawSmallStepButton(minusRect, "−", comp.energyThresholdPercent > 0f))
            {
                comp.energyThresholdPercent = Mathf.Max(0f, comp.energyThresholdPercent - RailStepUtility.DeltaFromModifiers());
                energyBuffer = comp.energyThresholdPercent.ToString("0.#");
            }

            float value = comp.energyThresholdPercent;
            Widgets.TextFieldNumeric(fieldRect, ref value, ref energyBuffer, 0f, 100f);
            comp.energyThresholdPercent = value;

            if (ColonialOfficeUIUtility.DrawSmallStepButton(plusRect, "+", comp.energyThresholdPercent < 100f))
            {
                comp.energyThresholdPercent = Mathf.Min(100f, comp.energyThresholdPercent + RailStepUtility.DeltaFromModifiers());
                energyBuffer = comp.energyThresholdPercent.ToString("0.#");
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(plusRect.xMax + 6f, rect.y, 40f, rect.height),
                "%",
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// 一个出口：左边是它的语义（"电量低于设定值"…），右边是五段方向选择器。
        /// 行标不带判据输出号——玩家认的是语义与方向，输出号是协议内部的事。
        /// 语义同时作为整行的悬浮说明（<c>rowTooltip</c> 是分段控件自带的参数，不用另画）。
        /// </summary>
        private void DrawExitRow(Rect row, int index)
        {
            string hint = comp.OutputHint(index);
            int selected = ToSegment(comp.CurrentBranch().Slot(index));

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(row.x, row.y, ExitLabelWidth, row.height),
                hint,
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            int picked = ColonialOfficeUIUtility.DrawSegmentedChoice(
                new Rect(row.x + ExitLabelWidth + ExitLabelGap, row.y,
                    row.xMax - row.x - ExitLabelWidth - ExitLabelGap, row.height),
                directionLabels,
                selected,
                null!,
                OutputAccent(index),
                forceAllDisabled: false,
                rowTooltip: hint);

            if (picked != selected)
            {
                comp.SetSlot(index, FromSegment(picked));
            }
        }

        /// <summary>方向 → 分段下标；留空落在最后一段。</summary>
        private static int ToSegment(RailDirection? direction)
        {
            return direction.HasValue ? (int)direction.Value : EmptySegmentIndex;
        }

        /// <summary>分段下标 → 方向；"空"那一段返回 null = 没有这条支线（机械体直行通过）。</summary>
        private static RailDirection? FromSegment(int segment)
        {
            return segment >= 0 && segment < EmptySegmentIndex ? (RailDirection)segment : null;
        }

        /// <summary>
        /// 三个出口各一个强调色，纯为分组——三个出口确实是三个去向。
        /// 用的是色板里现成的三档（军绿 / 暖铜 / 冷青），不新增颜色。
        /// </summary>
        private static Color OutputAccent(int index)
        {
            switch (index)
            {
                case 0:
                    return ColonialOfficeUIUtility.SpecMilitaryButton;
                case 1:
                    return ColonialOfficeUIUtility.SpecWarmCopper;
                default:
                    return ColonialOfficeUIUtility.SpecColdCyan;
            }
        }
    }

    /// <summary>
    /// 道岔的货物清单（"清单道岔"的判据参数）：直接用原版过滤界面，自带搜索框与分类树。
    /// **空清单 = 什么货物都不算匹配**，所以新造的道岔在配置之前，一切都走"清单外"那一出口。
    ///
    /// 这扇窗口只能换标题：主体是原版 <see cref="ThingFilterUI"/>，那套界面不提供换皮入口，
    /// 硬要改就得自己重写一遍物品选择器（那是独立的一件事）。
    /// </summary>
    public class Dialog_RailSwitchFilter : Window
    {
        private readonly CompRailBranch comp;
        private readonly ThingFilterUI.UIState uiState = new ThingFilterUI.UIState();

        public Dialog_RailSwitchFilter(CompRailBranch comp)
        {
            this.comp = comp;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(620f, 700f);

        public override void DoWindowContents(Rect inRect)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(0f, 0f, inRect.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_RailSwitch_FilterTitle".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);

            float y = Text.LineHeightOf(GameFont.Medium) + 8f;
            ThingFilterUI.DoThingFilterConfigWindow(
                new Rect(0f, y, inRect.width, inRect.height - y),
                uiState,
                comp.ItemFilter);
        }
    }
}
