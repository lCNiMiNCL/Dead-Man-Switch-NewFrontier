using System.Collections.Generic;
using System.Text;
using DMS.NF.Retrofit;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public enum PowerBufferState
    {
        Locked,
        Charging,
        Buffered,
        Draining
    }

    /// <summary>
    /// 通用蓄能缓冲：统一 AutoFacilities 与 MechCharger 的缓冲行为。
    /// </summary>
    public class CompPowerBuffer : ThingComp
    {
        private const int UpdateInterval = 60;
        private const float GridEnergyEpsilon = 1E-05f;

        private int _chargeTicks;
        private bool _bufferLocked = true;
        private int _unlockReadyUpdates;
        private bool _manualRunEnabled = true;
        private CompPowerTrader _powerTrader = null!;

        public CompProperties_PowerBuffer Props => (CompProperties_PowerBuffer)props;

        public int ChargeTicks => _chargeTicks;
        public bool AllowWork => IsManualRunActive() && _chargeTicks > 0;
        public bool IsBufferLocked => _bufferLocked && _chargeTicks <= 0;
        public int MaxChargeTicks => SafeMaxChargeTicks;
        public bool ManualRunEnabled => _manualRunEnabled;

        private int SafeMaxChargeTicks => Props.maxChargeTicks > 0 ? Props.maxChargeTicks : 1;
        private int SafeChargePerUpdate => Props.chargePerUpdate > 0 ? Props.chargePerUpdate : 1;
        private int SafeDrainPerUpdate => Props.drainPerUpdate > 0 ? Props.drainPerUpdate : 1;
        private int SafeUnlockGraceUpdates => Props.unlockGraceUpdates > 0 ? Props.unlockGraceUpdates : 0;

        private Texture2D ManualRunIcon => _manualRunEnabled
            ? ContentFinder<Texture2D>.Get(Props.manualRunOnIconPath, false) ?? (Texture2D)TexCommand.Install
            : ContentFinder<Texture2D>.Get(Props.manualRunOffIconPath, false) ?? (Texture2D)TexCommand.Install;

        private static bool IsSolarFlareActive(Map map)
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamed("SolarFlare", false);
            return def != null && map != null && map.gameConditionManager.ConditionIsActive(def);
        }

        private static bool GridHasUsableEnergy(CompPowerTrader powerTrader)
        {
            if (powerTrader == null)
                return false;
            PowerNet net = powerTrader.PowerNet;
            if (net == null)
                return false;
            if (DebugSettings.unlimitedPower)
                return true;
            return net.CurrentStoredEnergy() > GridEnergyEpsilon
                   || net.CurrentEnergyGainRate() > GridEnergyEpsilon;
        }

        private bool CanChargeNow(CompPowerTrader powerTrader)
        {
            bool powerOn = powerTrader.PowerOn;
            bool solarFlare = IsSolarFlareActive(parent.Map);
            return powerOn && !solarFlare && !_bufferLocked && GridHasUsableEnergy(powerTrader);
        }

        private PowerBufferState GetState(CompPowerTrader powerTrader)
        {
            if (IsBufferLocked)
                return PowerBufferState.Locked;
            if (_chargeTicks >= SafeMaxChargeTicks)
                return PowerBufferState.Buffered;
            return CanChargeNow(powerTrader) ? PowerBufferState.Charging : PowerBufferState.Draining;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            ValidateParametersOnce();
            _powerTrader = parent.TryGetComp<CompPowerTrader>();
            if (!SupportsManualRunToggle())
                _manualRunEnabled = true;
            // 按当前蓄能值纠正锁状态，避免运行态出现自相矛盾。
            if (_chargeTicks > 0)
                _bufferLocked = false;
        }

        public override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            if (signal == "retrofitted")
            {
                // 触发下个结算周期立即用新改造缓存重算功率档位
                if (_powerTrader != null)
                    _powerTrader.PowerOutput = GetDesiredPowerConsumption(_powerTrader);
            }
        }

        public override void CompTick()
        {
            if (_powerTrader == null || !parent.IsHashIntervalTick(UpdateInterval))
                return;

            UpdateCharge(_powerTrader);
            float desired = GetDesiredPowerConsumption(_powerTrader);
            if (_powerTrader.PowerOutput != desired)
                _powerTrader.PowerOutput = desired;
        }

        private void TryUnlockIfLocked(CompPowerTrader powerTrader)
        {
            if (!_bufferLocked)
                return;

            if (!GridHasUsableEnergy(powerTrader))
            {
                _unlockReadyUpdates = 0;
                return;
            }

            int grace = SafeUnlockGraceUpdates;
            if (grace <= 0)
            {
                _bufferLocked = false;
                _unlockReadyUpdates = 0;
                return;
            }

            _unlockReadyUpdates++;
            if (_unlockReadyUpdates >= grace)
            {
                _bufferLocked = false;
                _unlockReadyUpdates = 0;
            }
        }

        private void UpdateCharge(CompPowerTrader powerTrader)
        {
            TryUnlockIfLocked(powerTrader);
            int maxCharge = SafeMaxChargeTicks;
            if (CanChargeNow(powerTrader))
            {
                int next = _chargeTicks + SafeChargePerUpdate;
                _chargeTicks = next > maxCharge ? maxCharge : next;
                return;
            }

            // 手动停机时不消耗缓冲电量（仅保留充电分支）。
            if (!_manualRunEnabled)
                return;

            _chargeTicks -= SafeDrainPerUpdate;
            if (_chargeTicks < 0)
                _chargeTicks = 0;
            if (_chargeTicks == 0)
                _bufferLocked = true;
        }

        private static float ApplyRetrofitPowerTweaks(float basePower, CompRetrofittable retrofit, bool chargingTier)
        {
            if (retrofit == null)
                return basePower;

            float factor = chargingTier
                ? retrofit.GetPowerConsumptionFactorWork()
                : retrofit.GetPowerConsumptionFactorIdle();
            float finalPower = basePower + basePower * factor + retrofit.GetPowerConsumptionOffset();
            return finalPower < 0f ? 0f : finalPower;
        }

        private static float ComputeDesiredPowerOutput(
            CompPowerTrader powerTrader,
            int chargeTicks,
            int maxCharge,
            bool bufferLocked,
            bool manualRunActive,
            CompProperties_PowerBuffer props,
            CompRetrofittable retrofitComp)
        {
            if (powerTrader == null)
                return 0f;

            if (!manualRunActive)
                return 0f;

            if (chargeTicks >= maxCharge)
            {
                if (!props.consumePowerWhenFull)
                    return 0f;
                float fullTier = ApplyRetrofitPowerTweaks(props.powerFullWatts, retrofitComp, false);
                return -fullTier;
            }

            bool solarFlare = powerTrader.parent.Map != null &&
                              IsSolarFlareActive(powerTrader.parent.Map);
            bool canCharge = powerTrader.PowerOn && !solarFlare && !bufferLocked && GridHasUsableEnergy(powerTrader);
            if (canCharge)
            {
                float chargingTier = ApplyRetrofitPowerTweaks(props.powerChargingWatts, retrofitComp, true);
                return -chargingTier;
            }

            return 0f;
        }

        private float GetDesiredPowerConsumption(CompPowerTrader powerTrader)
        {
            CompRetrofittable retrofitComp = parent.GetComp<CompRetrofittable>();
            return ComputeDesiredPowerOutput(
                powerTrader,
                _chargeTicks,
                SafeMaxChargeTicks,
                _bufferLocked,
                IsManualRunActive(),
                Props,
                retrofitComp);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
                yield return g;

            if (SupportsManualRunToggle())
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "DMSNF_AutoFacility_ToggleRun".Translate(),
                    defaultDesc = "DMSNF_AutoFacility_ToggleRunDesc".Translate(),
                    icon = ManualRunIcon,
                    isActive = () => _manualRunEnabled,
                    toggleAction = () => _manualRunEnabled = !_manualRunEnabled
                };
            }

            if (DebugSettings.godMode && SupportsManualRunToggle())
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AutoFacility_GodSetChargeFull".Translate(),
                    action = SetChargeToFullForDebug
                };

                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AutoFacility_GodSetChargeZero".Translate(),
                    action = SetChargeToZeroForDebug
                };
            }

            if (!Prefs.DevMode)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_AutoFacility_DevLogSnapshot".Translate(),
                action = LogFacilitySnapshot
            };
        }

        private bool SupportsManualRunToggle()
        {
            return parent.GetComp<CompAutoMiner>() != null
                   || parent.GetComp<CompFuelAndPowerSpawner>() != null;
        }

        private bool IsManualRunActive()
        {
            return SupportsManualRunToggle() ? _manualRunEnabled : true;
        }

        private void SetChargeToFullForDebug()
        {
            _chargeTicks = SafeMaxChargeTicks;
            _bufferLocked = false;
            _unlockReadyUpdates = 0;
            RefreshPowerOutputImmediate();
        }

        private void SetChargeToZeroForDebug()
        {
            _chargeTicks = 0;
            _bufferLocked = true;
            _unlockReadyUpdates = 0;
            RefreshPowerOutputImmediate();
        }

        private void RefreshPowerOutputImmediate()
        {
            if (_powerTrader != null)
                _powerTrader.PowerOutput = GetDesiredPowerConsumption(_powerTrader);
        }

        private void LogFacilitySnapshot()
        {
            CompRefuelable refuel = parent.GetComp<CompRefuelable>();
            CompAutoMiner miner = parent.GetComp<CompAutoMiner>();
            CompFuelAndPowerSpawner spawner = parent.GetComp<CompFuelAndPowerSpawner>();

            bool hasFuelComp = refuel != null;
            bool hasFuel = refuel != null && refuel.HasFuel;
            string powerOut = _powerTrader == null ? "n/a" : _powerTrader.PowerOutput.ToString("F0");
            string minerState = miner == null ? "n/a" : (miner.IsWorkingNow ? "working" : "idle");
            string spawnerState = spawner == null ? "n/a" : spawner.GetDebugState();

            Log.Message(
                $"[DMSNF] AutoFacility Snapshot: def={parent.def.defName}, manualRun={_manualRunEnabled}, allowWork={AllowWork}, " +
                $"locked={IsBufferLocked}, charge={_chargeTicks}/{SafeMaxChargeTicks}, rate(+/-)={SafeChargePerUpdate}/{SafeDrainPerUpdate}, " +
                $"hasFuelComp={hasFuelComp}, hasFuel={hasFuel}, powerOutput={powerOut}, miner={minerState}, spawner={spawnerState}");
        }

        private void ValidateParametersOnce()
        {
            if (Props.maxChargeTicks <= 0 || Props.chargePerUpdate <= 0 || Props.drainPerUpdate <= 0)
            {
                Log.Warning(
                    $"[DMSNF] PowerBuffer invalid props on {parent.def.defName}: " +
                    $"maxChargeTicks={Props.maxChargeTicks}, chargePerUpdate={Props.chargePerUpdate}, drainPerUpdate={Props.drainPerUpdate}. " +
                    "Fallback safe values will be used.");
            }
        }

        public override string CompInspectStringExtra()
        {
            var sb = new StringBuilder();
            int drainPerUpdate = SafeDrainPerUpdate;
            int updatesRemaining = _chargeTicks / drainPerUpdate;
            int ticksRemaining = updatesRemaining * UpdateInterval;
            sb.AppendLine("DMSNF_AutoFacility_BufferDuration".Translate(ticksRemaining.ToStringTicksToPeriod()));
            if (IsBufferLocked)
                sb.AppendLine("DMSNF_AutoFacility_BufferLocked".Translate());

            if (Prefs.DevMode)
            {
                PowerBufferState state = _powerTrader == null ? PowerBufferState.Locked : GetState(_powerTrader);
                sb.AppendLine($"[Dev] BufferState={state}, Charge={_chargeTicks}/{SafeMaxChargeTicks}");
                sb.AppendLine($"[Dev] Rate(+/-)={SafeChargePerUpdate}/{SafeDrainPerUpdate}, UnlockGrace={SafeUnlockGraceUpdates}");
            }

            return sb.ToString().TrimEnd();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            // 默认值用于未写入字段时的稳定初始化。
            Scribe_Values.Look(ref _chargeTicks, "chargeTicks", 0);
            Scribe_Values.Look(ref _bufferLocked, "bufferLocked", true);
            Scribe_Values.Look(ref _unlockReadyUpdates, "unlockReadyUpdates", 0);
            Scribe_Values.Look(ref _manualRunEnabled, "manualRunEnabled", true);
        }
    }
}
