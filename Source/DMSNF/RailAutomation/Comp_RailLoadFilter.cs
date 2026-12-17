using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailLoadFilter : CompProperties
    {
        public CompProperties_RailLoadFilter()
        {
            compClass = typeof(CompRailLoadFilter);
        }
    }

    /// <summary>
    /// 装货站过滤：默认关闭（旧行为 = 照单全收）。
    /// 开启后，只有通过 ThingFilter 的物品才会被装货站捡起。
    /// </summary>
    public class CompRailLoadFilter : ThingComp
    {
        private bool filterEnabled;
        private ThingFilter filter = new ThingFilter();

        public ThingFilter Filter => filter;

        public bool FilterEnabled
        {
            get => filterEnabled;
            set => filterEnabled = value;
        }

        public bool Allows(Thing? thing)
        {
            return !filterEnabled || (thing != null && filter.Allows(thing));
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref filterEnabled, "railLoadFilterEnabled", false);
            Scribe_Deep.Look(ref filter, "railLoadFilter");

            if (Scribe.mode == LoadSaveMode.PostLoadInit && filter == null)
            {
                filter = new ThingFilter();
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_RailLoadFilter_Gizmo".Translate(),
                defaultDesc = "DMSNF_RailLoadFilter_GizmoDesc".Translate(),
                icon = TexCommand.SelectShelf,
                action = () => Find.WindowStack.Add(new Dialog_RailLoadFilter(this))
            };
        }

        public override string CompInspectStringExtra()
        {
            string state = filterEnabled
                ? "DMSNF_RailLoadFilter_On".Translate(filter.AllowedDefCount).ToString()
                : "DMSNF_RailLoadFilter_Off".Translate().ToString();
            return "DMSNF_RailLoadFilter_Inspect".Translate(state).ToString();
        }

        public static CompRailLoadFilter? FindAt(Map map, IntVec3 cell)
        {
            if (map == null || !cell.InBounds(map))
            {
                return null;
            }

            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].Destroyed)
                {
                    continue;
                }

                CompRailLoadFilter? comp = (things[i] as ThingWithComps)?.GetComp<CompRailLoadFilter>();
                if (comp != null)
                {
                    return comp;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// 装货站过滤窗口：主体沿用原版 ThingFilterUI，只换标题与上方开关。
    /// </summary>
    public class Dialog_RailLoadFilter : Window
    {
        private const float Pad = 12f;
        private const float ToggleHeight = 28f;
        private const float Gap = 8f;

        private readonly CompRailLoadFilter comp;
        private readonly ThingFilterUI.UIState uiState = new ThingFilterUI.UIState();

        public Dialog_RailLoadFilter(CompRailLoadFilter comp)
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
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_RailLoadFilter_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + Gap;

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.x, y, 220f, ToggleHeight),
                comp.FilterEnabled
                    ? "DMSNF_RailLoadFilter_ToggleOn".Translate()
                    : "DMSNF_RailLoadFilter_ToggleOff".Translate(),
                true))
            {
                comp.FilterEnabled = !comp.FilterEnabled;
            }

            y += ToggleHeight + Gap;
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Tiny)),
                "DMSNF_RailLoadFilter_Hint".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Tiny) + Gap;

            ThingFilterUI.DoThingFilterConfigWindow(
                new Rect(inner.x, y, inner.width, inner.height - (y - inner.y)),
                uiState,
                comp.Filter);
        }
    }
}
