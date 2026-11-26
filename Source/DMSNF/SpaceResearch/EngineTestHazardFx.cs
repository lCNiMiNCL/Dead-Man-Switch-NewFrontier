using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace DMSNF.SpaceResearch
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

        /// <summary>烟雾强度 1.0 时每 tick 的烟团数（参考 DMSE EjectionColumn：静止设施 0.9~1.5/2 tick 量级）。</summary>
        internal const float SmokePuffsPerTickAtFullIntensity = 0.5f;

        /// <summary>单 tick 最多补发烟团数，防止极端 activity 配置刷爆 Fleck。</summary>
        private const int MaxPuffsPerTick = 8;

        /// <summary>单次处理时最多向几个房间分热，避免贴着一排房间时把热量摊得过薄。</summary>
        private const int MaxHeatRooms = 6;

        private static SoundDef? ignitionSound;
        private static SoundDef? completionSound;

        /// <summary>点火音：原版 <c>Explosion_Thump</c>（SoundDefOf 未暴露，走 Named 并缓存）。</summary>
        private static SoundDef IgnitionSound => ignitionSound ??= SoundDef.Named("Explosion_Thump");

        /// <summary>试车结束音：原版 <c>Explosion_Rocket</c>。</summary>
        private static SoundDef CompletionSound => completionSound ??= SoundDef.Named("Explosion_Rocket");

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
                PushHeatToRooms(map, rect, radius, activity.testStandHeatPerSecond);
            }

            if (activity.testStandBurnDamagePerSecond > 0f)
            {
                BurnPawnsAround(map, parent, rect, radius, activity.testStandBurnDamagePerSecond);
            }

            ThrowHeatShimmer(map, rect, radius);
        }

        /// <summary>试车进行中的持续浓烟：台体中心原地冒烟，向上/向外漂，越到后期越弱。</summary>
        internal static void ThrowRunningSmoke(Map map, Thing parent, AerospaceActivityDef activity, float progress01, int count)
        {
            if (map == null || parent == null || !parent.Spawned || count <= 0)
            {
                return;
            }

            if (count > MaxPuffsPerTick)
            {
                count = MaxPuffsPerTick;
            }

            Vector3 center = parent.TrueCenter();
            if (!center.ShouldSpawnMotesAt(map))
            {
                return;
            }

            Color tint = activity.testStandSmokeColor;
            float progress = Mathf.Clamp01(progress01);
            float speed = 0.35f * (1f - 0.5f * progress);

            for (int i = 0; i < count; i++)
            {
                Vector3 p = center + Gen.RandomHorizontalVector(0.45f);
                float scale = Rand.Range(1.1f, 1.7f);
                ThrowSmokePuff(map, p, Rand.Range(0f, 360f), speed * Rand.Range(0.85f, 1.15f), scale, Rand.Range(-1.5f, 1.5f), tint);
            }
        }

        /// <summary>点火瞬间：闪光 + 热光 + 火 + 一团浓烟 + 地面厚尘 + 一次注热 + 音效 + 轻震屏。</summary>
        internal static void SpawnIgnitionBurst(Map map, Thing parent, AerospaceActivityDef activity)
        {
            if (map == null || parent == null || !parent.Spawned)
            {
                return;
            }

            Vector3 c = parent.TrueCenter();
            if (!c.ShouldSpawnMotesAt(map))
            {
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                FleckMaker.ThrowExplosionInterior(c + Gen.RandomHorizontalVector(0.3f), map, FleckDefOf.ExplosionFlash);
            }

            FleckMaker.ThrowHeatGlow(parent.Position, map, 1.1f);
            for (int i = 0; i < 6; i++)
            {
                FleckMaker.ThrowFireGlow(c + Gen.RandomHorizontalVector(0.35f), map, Rand.Range(0.5f, 0.9f));
            }

            Color tint = activity?.testStandSmokeColor ?? Color.gray;
            for (int i = 0; i < 18; i++)
            {
                FleckMaker.ThrowSmoke(c + Gen.RandomHorizontalVector(0.6f), map, Rand.Range(1.6f, 2.6f));
            }

            for (int i = 0; i < 6; i++)
            {
                FleckMaker.ThrowDustPuffThick(c + Gen.RandomHorizontalVector(0.5f), map, 4.2f, Color.Lerp(Color.gray, tint, Rand.Value));
            }

            GenTemperature.PushHeat(parent, 180f);
            PlayOneShot(IgnitionSound, parent, map);
            ShakeCamera(0.8f);
        }

        /// <summary>试车结束：比点火更长的一口气，烟更浓、带火箭点燃音。</summary>
        internal static void SpawnCompletionBurst(Map map, Thing parent, AerospaceActivityDef activity)
        {
            if (map == null || parent == null || !parent.Spawned)
            {
                return;
            }

            Vector3 c = parent.TrueCenter();
            if (!c.ShouldSpawnMotesAt(map))
            {
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                FleckMaker.ThrowExplosionInterior(c + Gen.RandomHorizontalVector(0.3f), map, FleckDefOf.ExplosionFlash);
            }

            FleckMaker.ThrowHeatGlow(parent.Position, map, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                FleckMaker.ThrowFireGlow(c + Gen.RandomHorizontalVector(0.35f), map, Rand.Range(0.45f, 0.8f));
            }

            Color tint = activity?.testStandSmokeColor ?? Color.gray;
            for (int i = 0; i < 26; i++)
            {
                FleckMaker.ThrowSmoke(c + Gen.RandomHorizontalVector(0.85f), map, Rand.Range(1.8f, 2.9f));
            }

            for (int i = 0; i < 8; i++)
            {
                FleckMaker.ThrowDustPuffThick(c + Gen.RandomHorizontalVector(0.7f), map, 4.8f, Color.Lerp(Color.gray, tint, Rand.Value));
            }

            GenTemperature.PushHeat(parent, 240f);
            PlayOneShot(CompletionSound, parent, map);
            ShakeCamera(1f);
        }

        private static void ThrowSmokePuff(
            Map map,
            Vector3 position,
            float velocityAngleDeg,
            float velocitySpeed,
            float scale,
            float rotationRate,
            Color tint)
        {
            if (!position.ShouldSpawnMotesAt(map))
            {
                return;
            }

            FleckCreationData data = FleckMaker.GetDataStatic(position, map, FleckDefOf.Smoke, scale);
            data.velocityAngle = velocityAngleDeg;
            data.velocitySpeed = velocitySpeed;
            data.rotationRate = rotationRate * Rand.Range(0.85f, 1.15f);
            data.solidTimeOverride = data.scale * Rand.Range(1.65f, 2.45f);
            data.instanceColor = tint;
            map.flecks.CreateFleck(data);
        }

        /// <summary>把一次间隔的热量均分给半径内所有「不采用室外温度」的房间（穿墙加热基地内部）。</summary>
        private static void PushHeatToRooms(Map map, CellRect rect, float radius, float heatPerSecond)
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
                rooms[i].PushHeat(energy);
            }
        }

        /// <summary>半径内的血肉生物按距离衰减吃燃烧伤害（中心最高，边缘为 0）。</summary>
        private static void BurnPawnsAround(Map map, Thing parent, CellRect rect, float radius, float burnDamagePerSecond)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.Dead || pawn.Destroyed || !pawn.Spawned || !pawn.RaceProps.IsFlesh)
                {
                    continue;
                }

                float distance = DistanceToRect(pawn.Position, rect);
                float damagePerSecond = EngineTestHazardMath.BurnDamagePerSecondAt(distance, radius, burnDamagePerSecond);
                float amount = EngineTestHazardMath.DamagePerInterval(damagePerSecond, HeatIntervalTicks);
                if (amount <= 0.01f)
                {
                    continue;
                }

                pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, amount, 0f, -1f, parent));
            }
        }

        /// <summary>地面热浪：台体中心与前缘少量热光，配合烟雾表现高温。</summary>
        private static void ThrowHeatShimmer(Map map, CellRect rect, float radius)
        {
            Vector3 center = rect.CenterCell.ToVector3Shifted();
            if (!center.ShouldSpawnMotesAt(map))
            {
                return;
            }

            FleckMaker.ThrowHeatGlow(rect.CenterCell, map, Mathf.Clamp(radius * 0.16f, 0.55f, 1.4f));
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = center + Gen.RandomHorizontalVector(Mathf.Clamp(radius * 0.28f, 0.6f, 2.2f));
                FleckMaker.ThrowHeatGlow(p.ToIntVec3(), map, Rand.Range(0.4f, 0.75f));
            }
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

        /// <summary>点到一个矩形占地的最短水平距离（格）；在占地内为 0。</summary>
        private static float DistanceToRect(IntVec3 p, CellRect rect)
        {
            float dx = Mathf.Max(0f, Mathf.Max(rect.minX - p.x, p.x - rect.maxX));
            float dz = Mathf.Max(0f, Mathf.Max(rect.minZ - p.z, p.z - rect.maxZ));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
