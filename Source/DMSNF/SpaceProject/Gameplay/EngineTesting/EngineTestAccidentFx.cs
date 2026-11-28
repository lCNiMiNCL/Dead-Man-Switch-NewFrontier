using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 试车事故的表现与结算：火灾、爆炸、脱落。数值上限见 EngineTestAccidentMath。
    /// 脱落分两段，全部走原版 skyfaller：
    /// 1) DMSNF_EngineSeparationFlight 在台体处竖直离图（带尾焰与浓烟）；
    /// 2) 150 tick 后由 MapComponent_DMSNFEngineFall 记的预约，在落点生成
    ///    DMSNF_EngineWreckIncoming，砸穿可塌屋顶并把残骸吐出来。
    /// 厚岩顶不砸，落点也不会选在厚岩顶下面。
    /// </summary>
    internal static class EngineTestAccidentFx
    {
        /// <summary>飞离段时长（与 def 里 ticksToDiscardInReverse 一致）。</summary>
        private const int AscentTicks = 150;

        /// <summary>飞离结束后到残骸开始下落的间隔：60 tick = 1 秒。</summary>
        private const int FallDelayAfterAscentTicks = 60;

        private static ThingDef? flightDef;
        private static ThingDef? wreckIncomingDef;

        internal static ThingDef FlightDef =>
            flightDef ??= ThingDef.Named("DMSNF_EngineSeparationFlight");

        internal static ThingDef WreckIncomingDef =>
            wreckIncomingDef ??= ThingDef.Named("DMSNF_EngineWreckIncoming");

        /// <summary>火灾：台体四周点几把火，台体自身吃燃烧伤害。</summary>
        internal static void StartFire(Map map, Thing stand)
        {
            if (map == null || stand == null || !stand.Spawned)
            {
                return;
            }

            CellRect rect = stand.OccupiedRect();
            List<IntVec3> cells = new List<IntVec3>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(rect.CenterCell, 2.6f, true))
            {
                if (cell.InBounds(map))
                {
                    cells.Add(cell);
                }
            }

            int fires = Rand.RangeInclusive(3, 6);
            for (int i = 0; i < fires && cells.Count > 0; i++)
            {
                IntVec3 cell = cells.RandomElement();
                FireUtility.TryStartFireIn(cell, map, Rand.Range(0.35f, 0.85f), stand);
            }

            stand.TakeDamage(new DamageInfo(DamageDefOf.Burn, Rand.Range(20f, 40f), 0f, -1f, stand));
            ThrowSmokeBurst(map, stand.DrawPos, 6);
            ShakeCamera(0.8f);
            SoundDef.Named("Fire_Crackle").PlayOneShot(SoundInfo.InMap(new TargetInfo(rect.CenterCell, map)));
        }

        /// <summary>爆炸：威力随装药提高，带起火与邻近格伤害。</summary>
        internal static void Explode(Map map, Thing stand, float charge)
        {
            if (map == null || stand == null || !stand.Spawned)
            {
                return;
            }

            float radius = Mathf.Max(2f, EngineTestAccidentMath.ExplosionRadius(charge));
            float t = Mathf.Clamp01((charge - 1.5f) / 0.5f);
            int damage = Mathf.RoundToInt(Mathf.Lerp(40f, 90f, t));

            GenExplosion.DoExplosion(
                stand.Position,
                map,
                radius,
                DamageDefOf.Bomb,
                stand,
                damage,
                -1f,
                applyDamageToExplosionCellsNeighbors: true,
                chanceToStartFire: 0.6f,
                damageFalloff: true);

            ShakeCamera(2f);
        }

        /// <summary>脱落：台体受损冒烟，发动机竖直飞离；1 秒后残骸从空中砸向落点。</summary>
        internal static void Separate(Map map, Thing stand, ThingDef? wreckDef)
        {
            if (map == null || stand == null || !stand.Spawned)
            {
                return;
            }

            stand.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 30f, 0f, -1f, stand));
            ThrowSmokeBurst(map, stand.DrawPos, 16);
            for (int i = 0; i < 6; i++)
            {
                FleckMaker.ThrowDustPuffThick(
                    stand.DrawPos + Gen.RandomHorizontalVector(1.2f),
                    map,
                    5f,
                    Color.gray);
            }

            ShakeCamera(1.6f);

            // 生成格取占地中心，不是 stand.Position（那是西南角格）。
            // 台体贴图里发动机画在中心偏北：4x4 台体 content 352x445 @ drawSize 5.818、drawOffset z 0.5，
            // 量出来的发动机 bbox 在世界 z = 南沿+1.0 ~ +4.4、重心 +2.34；飞行体是 1x1、DrawPos 取格中心，
            // CenterCell 在 4x4 时世界 z = 南沿+2.5，正好压在贴图上那台发动机上（x 只能取到 ±0.5 格，看不出来）。
            IntVec3 launchCell = stand.OccupiedRect().CenterCell;
            if (!launchCell.InBounds(map))
            {
                launchCell = stand.Position;
            }

            SkyfallerMaker.SpawnSkyfaller(FlightDef, launchCell, map);

            if (!TryFindCrashCell(map, stand.Position, out IntVec3 landing))
            {
                landing = stand.Position;
            }

            map.GetComponent<MapComponent_DMSNFEngineFall>()?.Schedule(
                landing,
                AscentTicks + FallDelayAfterAscentTicks,
                wreckDef!);
        }

        /// <summary>找一个能落的格子：不在厚岩顶下、不在台体附近、能站人。</summary>
        private static bool TryFindCrashCell(Map map, IntVec3 avoid, out IntVec3 result)
        {
            for (int i = 0; i < 500; i++)
            {
                IntVec3 cell = CellFinder.RandomCell(map);
                if (!cell.InBounds(map))
                {
                    continue;
                }

                if ((cell - avoid).LengthHorizontal < 12f)
                {
                    continue;
                }

                if (!cell.Standable(map))
                {
                    continue;
                }

                RoofDef? roof = map.roofGrid.RoofAt(cell);
                if (roof != null && roof.isThickRoof)
                {
                    continue;
                }

                result = cell;
                return true;
            }

            result = avoid;
            return false;
        }

        private static void ThrowSmokeBurst(Map map, Vector3 position, int count)
        {
            if (!position.ShouldSpawnMotesAt(map))
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                FleckMaker.ThrowSmoke(
                    position + Gen.RandomHorizontalVector(1.1f),
                    map,
                    Rand.Range(1.2f, 2.4f));
            }
        }

        private static void ShakeCamera(float magnitude)
        {
            Find.CameraDriver?.shaker?.DoShake(magnitude);
        }
    }
}