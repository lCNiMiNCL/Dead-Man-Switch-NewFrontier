using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public enum DrillingCommissionPhase
    {
        /// <summary>建成后，等待把钻探材料搬到位。</summary>
        AwaitingMaterial,
        /// <summary>材料齐备，正在钻探（此阶段不产出）。</summary>
        Drilling,
        /// <summary>钻探完成，建筑进入正常产出状态。</summary>
        Complete
    }

    /// <summary>
    /// 三段式开工流程：搬运钻探材料(需求条) -> 钻探期(进度条) -> 完成(解除产出封锁)。
    /// 产出封锁由 <see cref="Patch_FuelSpawner_RespectCommission"/> 的前缀实现，
    /// 因此本组件不需要改动 CompFuelAndPowerSpawner 的内部逻辑。
    /// </summary>
    [StaticConstructorOnStartup]
    public class CompDrillingCommission : ThingComp
    {
        private DrillingCommissionPhase phase = DrillingCommissionPhase.AwaitingMaterial;
        private int materialDelivered;
        private int drillingTicksRemaining = -1;

        private static readonly Material MaterialBarFilledMat =
            SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.55f, 0.65f, 0.78f));

        private static readonly Material DrillBarFilledMat =
            SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.90f, 0.72f, 0.24f));

        private static readonly Material BarUnfilledMat =
            SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.15f, 0.15f, 0.15f));

        public CompProperties_DrillingCommission Props => (CompProperties_DrillingCommission)props;

        public DrillingCommissionPhase Phase => phase;

        public bool IsComplete => phase == DrillingCommissionPhase.Complete;

        /// <summary>是否还缺钻探材料（搬运工与工作分配据此判断）。</summary>
        public bool NeedsMaterial =>
            phase == DrillingCommissionPhase.AwaitingMaterial && materialDelivered < Props.requiredSteel;

        /// <summary>还差多少钢铁。</summary>
        public int MaterialRemaining => Mathf.Max(0, Props.requiredSteel - materialDelivered);

        public float MaterialFill =>
            Props.requiredSteel <= 0 ? 1f : Mathf.Clamp01((float)materialDelivered / Props.requiredSteel);

        public float DrillFill =>
            Props.drillingTicks <= 0 ? 1f : Mathf.Clamp01(1f - (float)drillingTicksRemaining / Props.drillingTicks);

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (phase == DrillingCommissionPhase.Drilling && drillingTicksRemaining < 0)
            {
                drillingTicksRemaining = Mathf.Max(0, Props.drillingTicks);
            }
            // 配置为 0 材料时直接进入钻探。
            if (phase == DrillingCommissionPhase.AwaitingMaterial && Props.requiredSteel <= 0)
            {
                BeginDrilling();
            }
        }

        /// <summary>搬运工把一批钢铁送入时调用。</summary>
        public void AddMaterial(int amount)
        {
            if (phase != DrillingCommissionPhase.AwaitingMaterial || amount <= 0)
            {
                return;
            }
            materialDelivered = Mathf.Min(Props.requiredSteel, materialDelivered + amount);
            if (materialDelivered >= Props.requiredSteel)
            {
                BeginDrilling();
            }
        }

        private void BeginDrilling()
        {
            phase = DrillingCommissionPhase.Drilling;
            drillingTicksRemaining = Mathf.Max(0, Props.drillingTicks);
            if (drillingTicksRemaining == 0)
            {
                FinishDrilling();
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (phase != DrillingCommissionPhase.Drilling || !parent.Spawned)
            {
                return;
            }
            if (!Gen.IsHashIntervalTick(parent, 60))
            {
                return;
            }
            if (Props.requirePowerDuringDrilling && !HasBufferPower())
            {
                return; // 没电时钻探暂停，进度保留。
            }
            drillingTicksRemaining -= 60;
            if (drillingTicksRemaining <= 0)
            {
                drillingTicksRemaining = 0;
                FinishDrilling();
            }
        }

        private bool HasBufferPower()
        {
            CompPowerBuffer buffer = parent.GetComp<CompPowerBuffer>();
            return buffer == null || buffer.AllowWork;
        }

        private void FinishDrilling()
        {
            phase = DrillingCommissionPhase.Complete;
            if (Props.resetSpawnerOnComplete)
            {
                CompFuelAndPowerSpawner spawner = parent.GetComp<CompFuelAndPowerSpawner>();
                spawner?.ResetSpawnTimerAfterCommission();
            }
            Messages.Message("DMSNF_DrillCommission_Complete".Translate(parent.LabelShort),
                parent, MessageTypeDefOf.PositiveEvent, false);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (IsComplete)
            {
                return;
            }

            bool awaiting = phase == DrillingCommissionPhase.AwaitingMaterial;
            GenDraw.FillableBarRequest request = new GenDraw.FillableBarRequest
            {
                center = drawLoc + Props.barOffset,
                size = Props.barSize,
                fillPercent = awaiting ? MaterialFill : DrillFill,
                filledMat = awaiting ? MaterialBarFilledMat : DrillBarFilledMat,
                unfilledMat = BarUnfilledMat
            };
            Rot4 rotation = parent.Rotation;
            rotation.Rotate(RotationDirection.Clockwise);
            request.rotation = rotation;
            GenDraw.DrawFillableBar(request);
        }

        internal TaggedString GetFacilityStatusLine()
        {
            if (phase == DrillingCommissionPhase.AwaitingMaterial)
            {
                return "DMSNF_DrillCommission_NeedsMaterial".Translate(
                    materialDelivered, Props.requiredSteel);
            }

            if (Props.requirePowerDuringDrilling && !HasBufferPower())
            {
                return "DMSNF_DrillCommission_NoPower".Translate();
            }

            return "DMSNF_DrillCommission_Drilling".Translate(
                GenDate.ToStringTicksToPeriod(drillingTicksRemaining, true, false, true, true, false),
                (DrillFill * 100f).ToString("F0"));
        }

        internal Color GetFacilityStatusColor()
        {
            if (phase == DrillingCommissionPhase.AwaitingMaterial)
            {
                return Color.yellow;
            }

            if (Props.requirePowerDuringDrilling && !HasBufferPower())
            {
                return Color.red;
            }

            return Color.green;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }

            if (!DebugSettings.godMode)
            {
                yield break;
            }

            if (phase == DrillingCommissionPhase.AwaitingMaterial)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_DrillCommission_DevFillMaterial".Translate(),
                    action = DevFillMaterial
                };
                yield break;
            }

            if (phase != DrillingCommissionPhase.Drilling)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_DrillCommission_DevAdvanceDay".Translate(),
                action = () => DevAdvanceDrilling(GenDate.TicksPerDay)
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_DrillCommission_DevComplete".Translate(),
                action = DevCompleteDrilling
            };
        }

        private void DevAdvanceDrilling(int ticks)
        {
            if (phase != DrillingCommissionPhase.Drilling)
            {
                return;
            }

            drillingTicksRemaining = Mathf.Max(0, drillingTicksRemaining - ticks);
            if (drillingTicksRemaining <= 0)
            {
                FinishDrilling();
            }
        }

        private void DevCompleteDrilling()
        {
            if (phase != DrillingCommissionPhase.Drilling)
            {
                return;
            }

            drillingTicksRemaining = 0;
            FinishDrilling();
        }

        private void DevFillMaterial()
        {
            if (phase != DrillingCommissionPhase.AwaitingMaterial)
            {
                return;
            }

            materialDelivered = Props.requiredSteel;
            BeginDrilling();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            string phaseName = phase.ToString();
            Scribe_Values.Look(ref phaseName, "drillPhase", nameof(DrillingCommissionPhase.AwaitingMaterial));
            if (System.Enum.TryParse(phaseName, out DrillingCommissionPhase parsed))
            {
                phase = parsed;
            }
            Scribe_Values.Look(ref materialDelivered, "drillMaterial", 0);
            Scribe_Values.Look(ref drillingTicksRemaining, "drillTicks", -1);
        }
    }
}
