using RimWorld;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Verse;
using DMS.NF.Retrofit;

namespace DMSNF
{
    public class CompFuelAndPowerSpawner : ThingComp
    {
        private int ticksUntilSpawn = -1;
        private int checkInterval = 60;
        private CompRetrofittable retrofitComp = null!;
        private CompPowerBuffer bufferComp = null!;
        private float cachedTickMult = 1f;
        private float cachedOutputMult = 1f;

        public CompProperties_FuelAndPowerSpawner Props =>
            (CompProperties_FuelAndPowerSpawner)this.props;

        private CompRefuelable RefuelComp => parent.GetComp<CompRefuelable>();

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            checkInterval = Props.checkIntervalTicks < 1 ? 1 : Props.checkIntervalTicks;
            ValidateParametersOnce();

            retrofitComp = parent.GetComp<CompRetrofittable>();
            bufferComp = parent.GetComp<CompPowerBuffer>();
            RecalculateCaches();

            if (ticksUntilSpawn < 0)
                ticksUntilSpawn = Props.spawnIntervalTicks;
        }

        public override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            if (signal == "retrofitted")
            {
                if (retrofitComp == null)
                    retrofitComp = parent.GetComp<CompRetrofittable>();
                RecalculateCaches();
            }
        }

        public override void CompTick()
        {
            base.CompTick();

            bool hasElectricity = HasElectricityForWork();
            if (RefuelComp != null && RefuelComp.HasFuel && hasElectricity)
                RefuelComp.Notify_UsedThisTick();

            if (GenTicks.TicksGame % checkInterval != 0) return;

            if (!hasElectricity) return;
            if (RefuelComp == null || !RefuelComp.HasFuel) return;

            int effectiveDelta = GetEffectiveTickDelta();
            ticksUntilSpawn -= effectiveDelta;
            if (ticksUntilSpawn < 0)
                ticksUntilSpawn = 0;

            if (ticksUntilSpawn > 0) return;

            SpawnProduct();
            ticksUntilSpawn = Props.spawnIntervalTicks;
        }

        /// <summary>
        /// 钻探完成后，把下一批产出的倒计时恢复为完整周期。
        /// 由同程序集的 CompDrillingCommission 调用。
        /// </summary>
        internal void ResetSpawnTimerAfterCommission()
        {
            ticksUntilSpawn = Props.spawnIntervalTicks;
        }

        private bool HasElectricityForWork()
        {
            return bufferComp != null && bufferComp.AllowWork;
        }

        private int GetEffectiveTickDelta()
        {
            int delta = (int)(checkInterval * cachedTickMult);
            if (delta < 1)
                delta = 1;

            return delta;
        }

        private void RecalculateCaches()
        {
            float speedMult = 1f;
            float outputMult = 1f;

            if (retrofitComp != null)
            {
                speedMult = 1f + retrofitComp.GetWorkSpeedFactor();
                outputMult = 1f + retrofitComp.GetOutputFactor();
            }

            cachedTickMult = speedMult < 0.1f ? 0.1f : speedMult;
            cachedOutputMult = outputMult < 0.1f ? 0.1f : outputMult;
        }

        private void SpawnProduct()
        {
            if (!parent.Spawned || parent.Map == null) return;
            if (Props.thingToSpawn == null || Props.spawnCount <= 0) return;

            int count = GenMath.RoundRandom(Props.spawnCount * cachedOutputMult);
            if (count < 1) count = 1;

            Thing thing = ThingMaker.MakeThing(Props.thingToSpawn);
            thing.stackCount = count;

            IntVec3 placeCell = parent.InteractionCell;
            if (!placeCell.IsValid || !placeCell.InBounds(parent.Map))
                placeCell = parent.Position;

            GenPlace.TryPlaceThing(thing, placeCell, parent.Map, ThingPlaceMode.Near);
        }

        public override string CompInspectStringExtra()
        {
            var sb = new StringBuilder(96);

            bool stoppedByPlayer = bufferComp != null && !bufferComp.ManualRunEnabled;
            if (stoppedByPlayer)
                sb.AppendLine("DMSNF_AutoFacility_StoppedByPlayer".Translate().Colorize(Color.red));

            CompDrillingCommission? commission = parent.GetComp<CompDrillingCommission>();
            bool commissioning = commission != null && !commission.IsComplete;

            if (!stoppedByPlayer && commissioning)
            {
                sb.AppendLine(commission!.GetFacilityStatusLine()
                    .Colorize(commission.GetFacilityStatusColor()));
            }
            else if (!stoppedByPlayer)
            {
                bool hasBuffer = HasElectricityForWork();
                bool hasFuel = RefuelComp != null && RefuelComp.HasFuel;
                if (!hasBuffer && !hasFuel)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoBufferAndFuel".Translate().Colorize(Color.red));
                else if (!hasBuffer)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoBuffer".Translate().Colorize(Color.red));
                else if (!hasFuel)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoFuel".Translate().Colorize(Color.red));
                else
                    sb.AppendLine("DMSNF_AutoFacility_Running".Translate().Colorize(Color.green));
            }

            if (commissioning || !Props.writeTimeLeftToSpawn)
                return sb.ToString().TrimEnd();

            int displayTicks = 0;
            if (ticksUntilSpawn > 0)
            {
                int delta = GetEffectiveTickDelta();
                int stepsRemaining = (ticksUntilSpawn + delta - 1) / delta;
                displayTicks = stepsRemaining * checkInterval;
            }

            string timeLeft = displayTicks > 0
                ? displayTicks.ToStringTicksToPeriod()
                : "0";

            sb.AppendLine("NextSpawnedItemIn".Translate(timeLeft));

            if (Prefs.DevMode)
            {
                int delta = GetEffectiveTickDelta();
                sb.AppendLine("DMSNF_FuelSpawner_DevPrecise".Translate(
                    ticksUntilSpawn.ToString(),
                    cachedTickMult.ToString("F3"),
                    delta.ToString()));
            }

            return sb.ToString().TrimEnd();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
                yield return g;

            if (!DebugSettings.godMode)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_FuelSpawner_DevForceTickStep".Translate(),
                action = () =>
                {
                    int delta = GetEffectiveTickDelta();
                    ticksUntilSpawn = Mathf.Max(0, ticksUntilSpawn - delta);
                }
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_FuelSpawner_DevCompleteBatch".Translate(),
                action = () =>
                {
                    SpawnProduct();
                    ticksUntilSpawn = Props.spawnIntervalTicks;
                }
            };

        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ticksUntilSpawn, "ticksUntilSpawn", -1);
        }

        public string GetDebugState()
        {
            bool hasBuffer = HasElectricityForWork();
            bool hasFuel = RefuelComp != null && RefuelComp.HasFuel;
            return $"t={ticksUntilSpawn},delta={GetEffectiveTickDelta()},tickMult={cachedTickMult:F3},outputMult={cachedOutputMult:F3},buffer={hasBuffer},fuel={hasFuel}";
        }

        private void ValidateParametersOnce()
        {
            if (Props.spawnIntervalTicks <= 0 || Props.checkIntervalTicks <= 0 || Props.spawnCount <= 0)
            {
                Log.Warning(
                    $"[DMSNF] FuelSpawner invalid props on {parent.def.defName}: spawnIntervalTicks={Props.spawnIntervalTicks}, " +
                    $"checkIntervalTicks={Props.checkIntervalTicks}, spawnCount={Props.spawnCount}. Runtime fallback clamps will apply.");
            }
        }
    }
}
