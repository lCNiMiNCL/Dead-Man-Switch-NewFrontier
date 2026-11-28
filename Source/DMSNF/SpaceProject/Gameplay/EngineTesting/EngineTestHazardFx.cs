using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using DMSNF.SpaceProject;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 试车台环境危害：把热量灌进附近房间、对范围内生物施加燃烧伤害、热浪与浓烟 Fleck。
    /// 数值全部来自 <see cref="AerospaceActivityDef"/> 的 <c>testStand*</c> 字段，按活动区分；
    /// 纯计算见 <see cref="EngineTestHazardMath"/>。
    /// 两点原版限制（参考 DMSE 的结论）：
    /// 1) 原版没有「室外局部气温」，<see cref="Room.PushHeat"/> 遇到 <see cref="Room.UsesOutdoorTemperature"/>
    ///    直接返回 false，所以室外只能靠灼伤与热浪表现，室内才有真实升温；
    /// 2) 本设施是静止的，烟雾不能用「按移动距离补点」的算法（距离恒为 0），
    ///    改为每 tick 固定颗数 + 累积器（同 DMSE 的 EjectionColumn 分支）。
    /// </summary>
    internal static class EngineTestHazardFx
    {
        /// <summary>注热与灼伤的处理间隔（tick）。与原版 <see cref="CompHeatPusher"/> 一致：60 tick = 1 秒。</summary>
        internal const int HeatIntervalTicks = 60;

        /// <summary>蒸汽强度 1.0 时每 tick 的尾焰团数（约 60 团/秒）。</summary>
        internal const float SmokePuffsPerTickAtFullIntensity = 1f;

        /// <summary>
        /// 喷口相对台体中心的纵向偏移（格）。贴图里喷管喇叭口的下沿在占地南沿上方 1.25 格，
        /// 台体中心在南沿上方 2 格，所以喷口在中心以南 0.75 格。
        /// </summary>
        private const float NozzleForwardOffset = -0.75f;

        /// <summary>单 tick 最多补发烟团数，防止极端 activity 配置刷爆 Fleck。</summary>
        private const int MaxPuffsPerTick = 8;

        /// <summary>单次处理时最多向几个房间分热，避免贴着一排房间时把热量摊得过薄。</summary>
        private const int MaxHeatRooms = 6;

        private static FleckDef? exhaustFleck;
        private static FleckDef? smokeFleck;

        /// <summary>尾焰 Fleck：短寿命、朝外喷，撞墙会停住（Def 里 collide=true）。</summary>
        private static FleckDef ExhaustFleck =>
            exhaustFleck ??= DefDatabase<FleckDef>.GetNamed("DMSNF_EngineExhaust");

        /// <summary>上升烟柱 Fleck：寿命更长，同样撞墙停住。</summary>
        private static FleckDef SmokeFleck =>
            smokeFleck ??= DefDatabase<FleckDef>.GetNamed("DMSNF_EngineSmoke");

        private static SoundDef? ignitionSound;

        /// <summary>点火音：原版 <c>Explosion_Thump</c>（SoundDefOf 未暴露，走 Named 并缓存）。</summary>
        private static SoundDef IgnitionSound => ignitionSound ??= SoundDef.Named("Explosion_Thump");

        /// <summary>每 <see cref="HeatIntervalTicks"/> 调一次：注热 + 灼伤 + 热浪。</summary>
        internal static void ApplyHeatHazard(Map map, Thing parent, AerospaceActivityDef activity)
        {
            if (map == null || parent == null || !parent.Spawned || activity == null)
            {
                return;
            }

            float radius = activity.testStandHeatRadius;
            if (radius <= 0f)
            {
                return;
            }

            CellRect rect = parent.OccupiedRect();

            if (activity.testStandHeatPerSecond > 0f)
            {
                PushHeatToRooms(map, rect, radius, activity.testStandHeatPerSecond, activity.testStandHeatTargetTemperature);
            }

            if (activity.testStandBurnDamagePerSecond > 0f)
            {
                BurnPawnsAround(map, parent, rect, activity.testStandBurnRadius, activity.testStandBurnDamagePerSecond);
            }
        }

        /// <summary>
        /// 试车中的尾焰：沿喷口轴线集中喷射，形成一条有方向的尾流。
        /// 内层是高速窄锥的暖色射流，外层是稍慢的白色蒸汽，都朝屏幕下方走，不做径向扩散。
        /// 粒子带 collide，撞墙会停住。
        /// </summary>
        internal static void ThrowRunningExhaust(Map map, Thing parent, AerospaceActivityDef activity, float progress01, int count)
        {
            if (map == null || parent == null || !parent.Spawned || count <= 0)
            {
                return;
            }

            if (count > MaxPuffsPerTick)
            {
                count = MaxPuffsPerTick;
            }

            Vector3 nozzle = NozzlePos(parent);
            if (!nozzle.ShouldSpawnMotesAt(map))
            {
                return;
            }

            Color steam = activity.testStandSmokeColor;
            Color warm = Color.Lerp(steam, new Color(1f, 0.82f, 0.55f), 0.45f);
            float progress = Mathf.Clamp01(progress01);
            float thrust = 1f - 0.3f * progress;

            for (int i = 0; i < count; i++)
            {
                // 内层：高速射流，横向只抖一点，速度快、锥角窄。
                float coreSpeed = Rand.Range(8f, 11f) * thrust;
                SpawnPuff(
                    map,
                    nozzle + Gen.RandomHorizontalVector(0.12f),
                    ExhaustFleck,
                    Rand.Range(1.2f, 1.9f),
                    new Vector3(Rand.Range(-0.1f, 0.1f) * coreSpeed, 0f, -coreSpeed),
                    warm,
                    Rand.Range(-180f, 180f));

                // 外层：白色蒸汽，锥角稍大、速度稍慢，包住射流。
                if (Rand.Chance(0.3f))
                {
                    float steamSpeed = Rand.Range(3.5f, 5f) * thrust;
                    SpawnPuff(
                        map,
                        nozzle + Gen.RandomHorizontalVector(0.2f),
                        SmokeFleck,
                        Rand.Range(2.2f, 3.2f),
                        new Vector3(Rand.Range(-0.28f, 0.28f) * steamSpeed, 0f, -steamSpeed),
                        steam,
                        Rand.Range(-90f, 90f));
                }

                // 喷口火焰：沿轴线铺一小段，保持橙色核心。
                if (Rand.Chance(0.12f))
                {
                    float distance = Rand.Range(0f, 1.1f);
                    FleckMaker.ThrowFireGlow(
                        nozzle + new Vector3(Rand.Range(-0.22f, 0.22f), 0f, -distance),
                        map,
                        Rand.Range(0.6f, 1f) * (1f - 0.3f * distance));
                }
            }
        }

        /// <summary>点火瞬间：闪光 + 热光 + 火 + 一团白蒸汽 + 地面厚尘 + 一次注热 + 音效 + 震屏。</summary>
        internal static void SpawnIgnitionBurst(Map map, Thing parent, AerospaceActivityDef activity)
        {
            if (map == null || parent == null || !parent.Spawned)
            {
                return;
            }

            Vector3 c = NozzlePos(parent);
            if (!c.ShouldSpawnMotesAt(map))
            {
                return;
            }

            for (int i = 0; i < 6; i++)
            {
                FleckMaker.ThrowExplosionInterior(c + Gen.RandomHorizontalVector(0.4f), map, FleckDefOf.ExplosionFlash);
            }

            FleckMaker.ThrowHeatGlow(NozzleCell(parent), map, 1.5f);
            for (int i = 0; i < 12; i++)
            {
                FleckMaker.ThrowFireGlow(c + Gen.RandomHorizontalVector(0.45f), map, Rand.Range(0.7f, 1.2f));
            }

            Color tint = activity?.testStandSmokeColor ?? Color.white;
            for (int i = 0; i < 30; i++)
            {
                float speed = Rand.Range(4f, 7f);
                SpawnPuff(
                    map,
                    c + Gen.RandomHorizontalVector(0.5f),
                    SmokeFleck,
                    Rand.Range(2.4f, 3.6f),
                    new Vector3(Rand.Range(-0.22f, 0.22f) * speed, 0f, -speed),
                    tint,
                    Rand.Range(-60f, 60f));
            }

            for (int i = 0; i < 10; i++)
            {
                FleckMaker.ThrowDustPuffThick(c + Gen.RandomHorizontalVector(0.7f), map, 5f, Color.Lerp(Color.gray, tint, Rand.Value));
            }

            GenTemperature.PushHeat(parent, 220f);
            PlayOneShot(IgnitionSound, parent, map);
            ShakeCamera(1f);
        }

        /// <summary>生成一颗带初速度与着色的 Fleck；位置无效时直接跳过。</summary>
        private static void SpawnPuff(
            Map map,
            Vector3 position,
            FleckDef? def,
            float scale,
            Vector3 velocity,
            Color tint,
            float rotationRate)
        {
            if (def == null || !position.ShouldSpawnMotesAt(map))
            {
                return;
            }

            FleckCreationData data = FleckMaker.GetDataStatic(position, map, def, scale);
            data.velocity = velocity;
            data.rotationRate = rotationRate;
            data.instanceColor = tint;
            map.flecks.CreateFleck(data);
        }

        /// <summary>
        /// 把一次间隔的热量均分给半径内所有「不采用室外温度」的房间（穿墙加热基地内部）。
        /// 设了目标温度时改为朝目标推进、不越过目标，避免小房间被烧到上千度。
        /// </summary>
        private static void PushHeatToRooms(
            Map map,
            CellRect rect,
            float radius,
            float heatPerSecond,
            float targetTemperature)
        {
            List<Room> rooms = new List<Room>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(rect.CenterCell, radius, true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                Room room = cell.GetRoom(map);
                if (room == null || room.UsesOutdoorTemperature || rooms.Contains(room))
                {
                    continue;
                }

                rooms.Add(room);
                if (rooms.Count >= MaxHeatRooms)
                {
                    break;
                }
            }

            if (rooms.Count == 0)
            {
                return;
            }

            float energy = EngineTestHazardMath.HeatEnergyPerInterval(heatPerSecond, HeatIntervalTicks) / rooms.Count;
            for (int i = 0; i < rooms.Count; i++)
            {
                Room room = rooms[i];
                if (targetTemperature > 0f)
                {
                    float step = EngineTestHazardMath.HeatStepTowardTarget(
                        energy,
                        room.CellCount,
                        room.Temperature,
                        targetTemperature);
                    if (step > 0f)
                    {
                        room.Temperature += step;
                    }

                    continue;
                }

                room.PushHeat(energy);
            }
        }

        /// <summary>
        /// 灼伤只烧紧贴台体的那一圈（8 邻格，切比雪夫距离 ≤ testStandBurnRadius）。
        /// 半径内满伤害、不做距离衰减；隔墙的人烧不到。
        /// </summary>
        private static void BurnPawnsAround(Map map, Thing parent, CellRect rect, float radius, float burnDamagePerSecond)
        {
            if (radius <= 0f || burnDamagePerSecond <= 0f)
            {
                return;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.Dead || pawn.Destroyed || !pawn.Spawned || !pawn.RaceProps.IsFlesh)
                {
                    continue;
                }

                float dx = Mathf.Max(0f, Mathf.Max(rect.minX - pawn.Position.x, pawn.Position.x - rect.maxX));
                float dz = Mathf.Max(0f, Mathf.Max(rect.minZ - pawn.Position.z, pawn.Position.z - rect.maxZ));
                if (!EngineTestHazardMath.WithinSquareRadius(dx, dz, radius))
                {
                    continue;
                }

                if (!GenSight.LineOfSight(rect.CenterCell, pawn.Position, map, true))
                {
                    continue;
                }

                float amount = EngineTestHazardMath.DamagePerInterval(burnDamagePerSecond, HeatIntervalTicks);
                if (amount <= 0.01f)
                {
                    continue;
                }

                pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, amount, 0f, -1f, parent));
            }
        }

        /// <summary>喷口位置：台体中心向南偏移到喷管喇叭口。</summary>
        private static Vector3 NozzlePos(Thing parent)
        {
            return parent.TrueCenter() + new Vector3(0f, 0f, NozzleForwardOffset);
        }

        /// <summary>喷口所在的格。</summary>
        private static IntVec3 NozzleCell(Thing parent)
        {
            return NozzlePos(parent).ToIntVec3();
        }

        private static void ShakeCamera(float magnitude)
        {
            Find.CameraDriver?.shaker?.DoShake(magnitude);
        }

        private static void PlayOneShot(SoundDef? sound, Thing parent, Map map)
        {
            if (sound == null)
            {
                return;
            }

            sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(parent.Position, map)));
        }
    }
}
