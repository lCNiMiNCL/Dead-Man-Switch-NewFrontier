// =============================================================
// 机体编号
// =============================================================
/// <summary>
/// 机体编号：可设置的整数编号（供编号道岔判据）＋它的设置窗口。
/// </summary>
using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailUnitId : CompProperties
    {
        public CompProperties_RailUnitId()
        {
            compClass = typeof(CompRailUnitId);
        }
    }

    /// <summary>
    /// 机体编号：给轨道机械体一个玩家可设置的整数编号，供"编号道岔"做分流判据
    /// （同一条线上给机体不同编号，就能按编号把货分到不同支线）。
    /// 默认 0——不动它时全体同路，行为与没有编号一样。
    /// </summary>
    public class CompRailUnitId : ThingComp
    {
        public int UnitId;

        private Building? homeStation;

        /// <summary>当前归属基站；基站被毁或引用失效时按未归属处理。</summary>
        public Building? HomeStation
        {
            get
            {
                if (homeStation == null || homeStation.Destroyed || !homeStation.Spawned)
                {
                    return null;
                }

                return homeStation;
            }
        }

        public Comp_RailBaseStation? HomeStationComp => HomeStation?.GetComp<Comp_RailBaseStation>();

        /// <summary>用于基站被销毁等 homeStation 已经不 spawned 的时刻；直接比较原始引用。</summary>
        public bool IsHomeStation(Thing? station)
        {
            return homeStation == station;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref UnitId, "railUnitId", 0);
            Scribe_References.Look(ref homeStation, "railHomeStation");

            if (Scribe.mode == LoadSaveMode.PostLoadInit && homeStation != null && homeStation.Destroyed)
            {
                homeStation = null;
            }
        }

        public override string CompInspectStringExtra()
        {
            string home = HomeStationComp?.parent.LabelCap.ToString() ?? "DMSNF_RailBaseStation_None".Translate().ToString();
            return "DMSNF_RailUnitId_Inspect".Translate(UnitId, home).ToString();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_RailUnitId_Gizmo".Translate(),
                defaultDesc = "DMSNF_RailUnitId_GizmoDesc".Translate(UnitId),
                icon = TexCommand.Draft,
                action = () => Find.WindowStack.Add(new Dialog_RailUnitId(this))
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_RailBaseStation_SetHomeGizmo".Translate(),
                defaultDesc = "DMSNF_RailBaseStation_SetHomeGizmoDesc".Translate(),
                icon = TexCommand.Install,
                action = OpenHomeStationMenu
            };
        }

        public void SetHomeStation(Comp_RailBaseStation? station)
        {
            homeStation = station?.parent as Building;
        }

        /// <summary>由 Comp_RailRider 在无任务、未移动时调用；达到归属基站停靠格则自动入库。</summary>
        public bool TryAutoDock(Pawn pawn)
        {
            Comp_RailBaseStation? station = HomeStationComp;
            return station != null && station.TryAutoDock(pawn);
        }

        private void OpenHomeStationMenu()
        {
            if (!(parent is Pawn pawn))
            {
                return;
            }

            Map? map = pawn.Map;
            if (map == null)
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Comp_RailBaseStation? station = buildings[i].GetComp<Comp_RailBaseStation>();
                if (station == null)
                {
                    continue;
                }

                int current = station.CurrentOccupancy;
                int capacity = station.Capacity;
                bool same = HomeStation == station.parent;
                bool full = current >= capacity && !same;
                string label = station.parent.LabelCap + "  (" + current + "/" + capacity + ")";
                if (full)
                {
                    label += "  " + "DMSNF_RailBaseStation_Full".Translate();
                }

                FloatMenuOption option = new FloatMenuOption(label, () =>
                {
                    if (!station.TryAssignHome(pawn, out string reason))
                    {
                        Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    }
                });
                option.Disabled = full;
                options.Add(option);
            }

            if (HomeStation != null)
            {
                options.Add(new FloatMenuOption("DMSNF_RailBaseStation_ClearHome".Translate(), () => SetHomeStation(null)));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("DMSNF_RailBaseStation_NoStation".Translate(), null));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    /// <summary>
    /// 机体编号的设置窗口：一个整数输入框 + ± 步进。
    /// 编号只在"编号道岔"的判据里被读，所以这里不做校验，负数也允许。
    /// 外观走 <see cref="ColonialOfficeUIUtility"/>，高度由内容算出。
    /// </summary>
    public class Dialog_RailUnitId : Window
    {
        private const float DialogWidth = 440f;
        private const float Pad = 12f;
        private const float ParamLabelWidth = 180f;
        private const float FieldWidth = 120f;
        private const float FieldHeight = 26f;
        private const float StepButtonSize = 24f;
        private const float ParamRowHeight = 30f;
        private const float HintGap = 10f;
        private const float RowGap = 12f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 28f;
        private const int ValueMinInt = -999999;
        private const int ValueMaxInt = 999999;

        private readonly CompRailUnitId comp;
        private string buffer;

        public Dialog_RailUnitId(CompRailUnitId comp)
        {
            this.comp = comp;
            buffer = comp.UnitId.ToString();
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(DialogWidth, MeasureContentHeight() + (2f * Pad) + (2f * Margin));

        private float MeasureContentHeight()
        {
            float height = Text.LineHeightOf(GameFont.Medium) + 8f;              // 标题
            height += (3f * Text.LineHeightOf(GameFont.Tiny)) + HintGap;          // 提示（封顶 3 行）
            height += ParamRowHeight + RowGap;                                    // 编号行
            height += ButtonHeight;                                               // 关闭
            return height;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont savedFont = Text.Font;
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_RailUnitId_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + 8f;

            ColonialOfficeUIUtility.DrawBriefDescription(
                inner, ref y, "DMSNF_RailUnitId_Hint".Translate(), GameFont.Tiny, HintGap);

            DrawValueRow(new Rect(inner.x, y, inner.width, ParamRowHeight));
            y += ParamRowHeight + RowGap;

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.xMax - ButtonWidth, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailSwitch_Close".Translate(),
                enabled: true))
            {
                Close();
            }

            Text.Font = savedFont;
        }

        private void DrawValueRow(Rect row)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(row.x, row.y, ParamLabelWidth, row.height),
                "DMSNF_RailUnitId_Value".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            float stepY = row.y + ((row.height - StepButtonSize) * 0.5f);
            Rect minusRect = new Rect(row.x + ParamLabelWidth, stepY, StepButtonSize, StepButtonSize);
            Rect fieldRect = new Rect(minusRect.xMax + 4f, row.y + ((row.height - FieldHeight) * 0.5f), FieldWidth, FieldHeight);
            Rect plusRect = new Rect(fieldRect.xMax + 4f, stepY, StepButtonSize, StepButtonSize);

            int value = comp.UnitId;
            int step = RailStepUtility.DeltaFromModifiers();

            if (ColonialOfficeUIUtility.DrawSmallStepButton(minusRect, "−", value > ValueMinInt))
            {
                value = Mathf.Max(ValueMinInt, value - step);
                buffer = value.ToString();
            }

            Widgets.TextFieldNumeric(fieldRect, ref value, ref buffer, ValueMinInt, ValueMaxInt);
            comp.UnitId = value;

            if (ColonialOfficeUIUtility.DrawSmallStepButton(plusRect, "+", value < ValueMaxInt))
            {
                value = Mathf.Min(ValueMaxInt, value + step);
                buffer = value.ToString();
                comp.UnitId = value;
            }
        }
    }
}
