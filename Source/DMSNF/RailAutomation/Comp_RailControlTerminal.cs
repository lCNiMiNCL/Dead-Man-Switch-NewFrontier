﻿using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF
{
    public class CompProperties_RailControlTerminal : CompProperties
    {
        public CompProperties_RailControlTerminal()
        {
            compClass = typeof(Comp_RailControlTerminal);
        }
    }

    /// <summary>
    /// 轨道控制终端：在玩家阵营的建筑 gizmo 里提供“轨道操控”入口。
    /// 实际窗口仍是全局的 <see cref="Dialog_RailControlHub"/>，本 comp 只负责入口与通电检查。
    /// </summary>
    public class Comp_RailControlTerminal : ThingComp
    {
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            Command_Action command = new Command_Action
            {
                defaultLabel = "DMSNF_RailControlTerminal_Gizmo".Translate(),
                defaultDesc = "DMSNF_RailControlTerminal_GizmoDesc".Translate(),
                icon = TexCommand.Install,
                action = () => Find.WindowStack.Add(new Dialog_RailControlHub())
            };

            CompPowerTrader? power = parent.GetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
            {
                command.Disabled = true;
                command.disabledReason = "DMSNF_RailControlTerminal_NoPower".Translate().ToString();
            }

            yield return command;
        }
    }
}
