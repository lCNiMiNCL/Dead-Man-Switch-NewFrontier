using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 试车控制台：研究员在这里远程推进试车台上的发动机试车，人不必站到台边（会被灼伤）。
    /// 控制台与试车台 1:1 连线，双向各存一个引用；任一侧被拆/被毁都会清空对侧引用，
    /// 若此时正在试车，本次试车判定失败（燃料已消耗、不发数据）。
    /// </summary>
    public sealed class Comp_AerospaceConsole : ThingComp
    {
        private Thing? linkedStandThing;

        public CompProperties_AerospaceConsole Props => (CompProperties_AerospaceConsole)props;

        /// <summary>已连线的试车台；未连线或已销毁返回 null。</summary>
        public Comp_AerospaceFacility? LinkedStand
        {
            get
            {
                if (linkedStandThing == null || linkedStandThing.Destroyed)
                {
                    return null;
                }

                return linkedStandThing.TryGetComp<Comp_AerospaceFacility>();
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref linkedStandThing, "dmsnfConsoleLinkedStand");
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (respawningAfterLoad)
            {
                return;
            }

            TryAutoLink(verbose: false);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            LoseLink("DMSNF_AerospaceProgram_TestFailedConsole");
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            base.PostDestroy(mode, previousMap);
            LoseLink("DMSNF_AerospaceProgram_TestFailedConsole");
        }

        /// <summary>对侧（试车台）被拆/被毁时清空自己的引用，不发失败消息（由试车台侧负责）。</summary>
        internal void ClearStandLink()
        {
            linkedStandThing = null;
        }

        /// <summary>断开连线；若正在试车，判定失败（燃料不退、不发数据）。</summary>
        public void Unlink()
        {
            Comp_AerospaceFacility? stand = LinkedStand;
            if (stand != null)
            {
                stand.FailTest("DMSNF_AerospaceProgram_TestFailedUnlink");
                if (stand.LinkedConsole == this)
                {
                    stand.SetConsoleLink(null);
                }
            }

            linkedStandThing = null;
        }

        /// <summary>手动连线：任一侧已被占用就拒绝。</summary>
        public bool TryLink(Comp_AerospaceFacility? stand)
        {
            if (stand == null || stand.parent == null || !stand.parent.Spawned)
            {
                Messages.Message("DMSNF_AerospaceConsole_NoTarget".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            if (stand.FacilityProps.kind != AerospaceFacilityKind.TestStand)
            {
                Messages.Message("DMSNF_AerospaceConsole_NotTestStand".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            Comp_AerospaceFacility? current = LinkedStand;
            if (current != null && current != stand)
            {
                Messages.Message(
                    "DMSNF_AerospaceConsole_ConsoleBusy".Translate(current.parent.Label),
                    MessageTypeDefOf.RejectInput,
                    false);
                return false;
            }

            Comp_AerospaceConsole? otherConsole = stand.LinkedConsole;
            if (otherConsole != null && otherConsole != this)
            {
                Messages.Message(
                    "DMSNF_AerospaceConsole_StandBusy".Translate(otherConsole.parent.Label),
                    MessageTypeDefOf.RejectInput,
                    false);
                return false;
            }

            linkedStandThing = stand.parent;
            stand.SetConsoleLink(parent);
            Messages.Message(
                "DMSNF_AerospaceConsole_Linked".Translate(stand.parent.Label),
                MessageTypeDefOf.PositiveEvent,
                false);
            return true;
        }

        /// <summary>自动连线：半径内最近的、未被连线的试车台。</summary>
        public bool TryAutoLink(bool verbose = true)
        {
            if (LinkedStand != null || !parent.Spawned || parent.Map == null)
            {
                return false;
            }

            Comp_AerospaceFacility? best = null;
            float bestDistance = float.MaxValue;
            foreach (Building building in parent.Map.listerBuildings.allBuildingsColonist)
            {
                Comp_AerospaceFacility? facility = building.TryGetComp<Comp_AerospaceFacility>();
                if (facility == null || facility.FacilityProps.kind != AerospaceFacilityKind.TestStand)
                {
                    continue;
                }

                if (facility.LinkedConsole != null)
                {
                    continue;
                }

                float distance = (building.Position - parent.Position).LengthHorizontal;
                if (distance > Props.autoLinkRadius || distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                best = facility;
            }

            if (best == null)
            {
                if (verbose)
                {
                    Messages.Message(
                        "DMSNF_AerospaceConsole_NoCandidate".Translate(),
                        MessageTypeDefOf.RejectInput,
                        false);
                }

                return false;
            }

            return TryLink(best);
        }

        public override string CompInspectStringExtra()
        {
            Comp_AerospaceFacility? stand = LinkedStand;
            if (stand == null)
            {
                return "DMSNF_AerospaceConsole_InspectNoLink".Translate().ToString();
            }

            // 没有进行中的试车时不要显示"进度 100%"：Progress01 在 totalWork=0 时返回 1，
            // 那是"没有剩余工作"的内部约定，不是给玩家看的进度。
            if (!stand.IsRunning)
            {
                return "DMSNF_AerospaceConsole_InspectLinkedIdle".Translate(stand.parent.Label).ToString();
            }

            return "DMSNF_AerospaceConsole_InspectLinked".Translate(
                stand.parent.Label,
                stand.Progress01.ToStringPercent()).ToString();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            Comp_AerospaceFacility? stand = LinkedStand;

            Command_Action open = new Command_Action
            {
                defaultLabel = "DMSNF_AerospaceConsole_Gizmo".Translate(),
                defaultDesc = "DMSNF_AerospaceConsole_GizmoDesc".Translate(),
                icon = CompLaunchable.LaunchCommandTex,
                action = () =>
                {
                    if (LinkedStand != null)
                    {
                        Find.WindowStack.Add(new Dialog_AerospaceProgram(LinkedStand));
                    }
                }
            };

            if (stand == null)
            {
                open.Disable("DMSNF_AerospaceConsole_NotLinked".Translate());
            }

            yield return open;

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_AerospaceConsole_LinkGizmo".Translate(),
                defaultDesc = "DMSNF_AerospaceConsole_LinkGizmoDesc".Translate(),
                action = BeginTargeting
            };

            if (stand != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AerospaceConsole_UnlinkGizmo".Translate(),
                    defaultDesc = "DMSNF_AerospaceConsole_UnlinkGizmoDesc".Translate(),
                    action = Unlink
                };
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_AerospaceConsole_AutoLinkGizmo".Translate(),
                defaultDesc = "DMSNF_AerospaceConsole_AutoLinkGizmoDesc".Translate(Props.autoLinkRadius.ToString("0")),
                action = () => TryAutoLink()
            };
        }

        private void BeginTargeting()
        {
            Find.Targeter.BeginTargeting(
                new TargetingParameters
                {
                    canTargetPawns = false,
                    canTargetItems = false,
                    canTargetBuildings = true,
                    canTargetLocations = false,
                    validator = t => IsLinkableStand(t.Thing)
                },
                t =>
                {
                    Comp_AerospaceFacility? target = t.Thing?.TryGetComp<Comp_AerospaceFacility>();
                    if (target != null)
                    {
                        TryLink(target);
                    }
                });
        }

        private static bool IsLinkableStand(Thing? thing)
        {
            if (thing == null)
            {
                return false;
            }

            Comp_AerospaceFacility? facility = thing.TryGetComp<Comp_AerospaceFacility>();
            return facility != null
                && facility.FacilityProps.kind == AerospaceFacilityKind.TestStand
                && facility.LinkedConsole == null;
        }

        /// <summary>失去连线（自己或试车台被拆/被毁）：正在试车则判失败，燃料不退、不发数据。</summary>
        private void LoseLink(string failReasonKey)
        {
            Comp_AerospaceFacility? stand = LinkedStand;
            if (stand != null)
            {
                stand.FailTest(failReasonKey);
                if (stand.LinkedConsole == this)
                {
                    stand.SetConsoleLink(null);
                }
            }

            linkedStandThing = null;
        }
    }
}
