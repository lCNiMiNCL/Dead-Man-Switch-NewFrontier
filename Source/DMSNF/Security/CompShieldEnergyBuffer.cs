using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompShieldEnergyBuffer : ThingComp
    {
        private const int UpdateInterval = 60;
        private const float GridEnergyEpsilon = 1E-05f;

        private int _chargeTicks;
        private bool _shieldDesiredOn;

        private CompPowerTrader _powerTrader = null!;

        public CompProperties_ShieldEnergyBuffer Props => (CompProperties_ShieldEnergyBuffer)props;

        public int ChargeTicks => _chargeTicks;

        public bool ShieldDesiredOn => _shieldDesiredOn;

        public bool ShieldFunctionalOn => _shieldDesiredOn && _chargeTicks > 0;

        private int SafeMaxChargeTicks => Props.maxChargeTicks > 0 ? Props.maxChargeTicks : 1;
        private int SafeChargePerUpdate => Props.chargePerUpdate > 0 ? Props.chargePerUpdate : 1;
        private int SafeDrainPerUpdate => Props.drainPerUpdate > 0 ? Props.drainPerUpdate : 1;

        public float ChargeLevel => MaxChargeTicks > 0 ? _chargeTicks / (float)MaxChargeTicks : 0f;

        public int MaxChargeTicks => SafeMaxChargeTicks;

        public override void PostPostMake()
        {
            base.PostPostMake();
            _powerTrader = parent.TryGetComp<CompPowerTrader>();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (_powerTrader == null)
                _powerTrader = parent.TryGetComp<CompPowerTrader>();
        }

        public override void PostDraw()
        {
            base.PostDraw();
            if (!parent.Spawned)
                return;
            if (Find.Selector == null || !Find.Selector.IsSelected(parent))
                return;
            var proj = parent.def.GetCompProperties<CompProperties_ProjectileInterceptor>();
            if (proj == null)
                return;
            GenDraw.DrawCircleOutline(parent.Position.ToVector3Shifted(), proj.radius);
        }

        private static bool IsSolarFlareActive(Map map)
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("SolarFlare");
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

        public override void CompTick()
        {
            if (_powerTrader == null)
                return;
            if (!parent.IsHashIntervalTick(UpdateInterval))
                return;

            bool shieldOn = _shieldDesiredOn && _chargeTicks > 0;

            if (shieldOn)
            {
                _chargeTicks -= SafeDrainPerUpdate;
                if (_chargeTicks <= 0)
                {
                    _chargeTicks = 0;
                    _shieldDesiredOn = false;
                }

                if (_powerTrader.PowerOutput != 0f)
                    _powerTrader.PowerOutput = 0f;
                return;
            }

            if (_chargeTicks >= SafeMaxChargeTicks)
            {
                _chargeTicks = SafeMaxChargeTicks;
                float fullDesired = Props.consumePowerWhenFull ? -Props.powerFullWatts : 0f;
                if (_powerTrader.PowerOutput != fullDesired)
                    _powerTrader.PowerOutput = fullDesired;
                return;
            }

            bool canCharge = _powerTrader.PowerOn && !IsSolarFlareActive(parent.Map)
                                                  && GridHasUsableEnergy(_powerTrader);
            float desired = 0f;
            if (canCharge)
            {
                int next = _chargeTicks + SafeChargePerUpdate;
                _chargeTicks = next > SafeMaxChargeTicks ? SafeMaxChargeTicks : next;
                desired = -Props.powerChargingWatts;
            }

            if (_powerTrader.PowerOutput != desired)
                _powerTrader.PowerOutput = desired;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
                yield return g;

            if (parent.Faction != Faction.OfPlayer)
                yield break;

            var toggle = new Command_Toggle
            {
                defaultLabel = "DMSNF_ShieldBuffer_GizmoLabel".Translate(),
                defaultDesc = "DMSNF_ShieldBuffer_GizmoDesc".Translate(),
                icon = _shieldDesiredOn
                    ? ContentFinder<Texture2D>.Get(Props.shieldOnIconPath)
                    : ContentFinder<Texture2D>.Get(Props.shieldOffIconPath),
                isActive = () => _shieldDesiredOn,
                toggleAction = () =>
                {
                    if (_shieldDesiredOn)
                    {
                        _shieldDesiredOn = false;
                        return;
                    }

                    if (_chargeTicks <= 0)
                        return;
                    _shieldDesiredOn = true;
                }
            };
            if (!_shieldDesiredOn && _chargeTicks <= 0)
                toggle.Disable("DMSNF_ShieldBuffer_NoCharge".Translate());
            yield return toggle;

            if (!Prefs.DevMode)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "DMSNF Shield Dev: Charge 100%",
                action = () =>
                {
                    _chargeTicks = SafeMaxChargeTicks;
                }
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF Shield Dev: Charge 50%",
                action = () =>
                {
                    _chargeTicks = SafeMaxChargeTicks / 2;
                    if (_chargeTicks <= 0)
                        _chargeTicks = 1;
                }
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF Shield Dev: Charge 0%",
                action = () =>
                {
                    _chargeTicks = 0;
                    _shieldDesiredOn = false;
                }
            };
        }

        public override string CompInspectStringExtra()
        {
            var sb = new StringBuilder();
            sb.AppendLine("DMSNF_ShieldBuffer_ChargePct".Translate(ChargeLevel.ToStringPercent("F0")));
            sb.Append(_shieldDesiredOn && _chargeTicks > 0
                ? "DMSNF_ShieldBuffer_StateOn".Translate()
                : "DMSNF_ShieldBuffer_StateOff".Translate());
            if (_chargeTicks < SafeMaxChargeTicks && !(_shieldDesiredOn && _chargeTicks > 0) &&
                _powerTrader != null && _powerTrader.PowerOutput < -1f)
                sb.AppendLine().Append("DMSNF_ShieldBuffer_Charging".Translate());

            if (Prefs.DevMode)
            {
                string state;
                if (_shieldDesiredOn && _chargeTicks > 0)
                    state = "ShieldOn";
                else if (_chargeTicks >= SafeMaxChargeTicks)
                    state = "Buffered";
                else if (_chargeTicks <= 0)
                    state = "Empty";
                else
                    state = "Idle";

                sb.AppendLine();
                sb.AppendLine($"[Dev] ShieldState={state}, Charge={_chargeTicks}/{SafeMaxChargeTicks}");
                sb.AppendLine(
                    $"[Dev] Rate(+/-)={SafeChargePerUpdate}/{SafeDrainPerUpdate}, FullPower={Props.consumePowerWhenFull}, FullWatts={Props.powerFullWatts}");
            }
            return sb.ToString().TrimEnd();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref _chargeTicks, "shieldBufCharge", 0);
            Scribe_Values.Look(ref _shieldDesiredOn, "shieldBufWantOn", false);
            if (_chargeTicks > SafeMaxChargeTicks)
                _chargeTicks = SafeMaxChargeTicks;
            if (_chargeTicks <= 0)
                _shieldDesiredOn = false;
        }
    }
}
