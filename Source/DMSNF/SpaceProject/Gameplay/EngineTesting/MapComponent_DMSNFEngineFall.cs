using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 脱落事故的落地调度：飞离段结束后等 1 秒，在落点生成坠落的 skyfaller（砸穿可塌屋顶后吐出残骸）。
    /// 只记「到点 tick + 落点 + 残骸 Def」，随存档保存，读档后继续。
    /// </summary>
    public sealed class MapComponent_DMSNFEngineFall : MapComponent
    {
        private List<int> dueTicks = new List<int>();
        private List<IntVec3> cells = new List<IntVec3>();
        private List<ThingDef> wrecks = new List<ThingDef>();

        public MapComponent_DMSNFEngineFall(Map map)
            : base(map)
        {
        }

        /// <summary>预约一次落地：delayTicks 之后在 cell 生成载着 wreck 的下落 skyfaller。</summary>
        public void Schedule(IntVec3 cell, int delayTicks, ThingDef wreck)
        {
            if (wreck == null)
            {
                return;
            }

            dueTicks.Add(Find.TickManager.TicksGame + Mathf.Max(0, delayTicks));
            cells.Add(cell);
            wrecks.Add(wreck);
        }

        public override void MapComponentTick()
        {
            if (dueTicks.Count == 0)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            for (int i = dueTicks.Count - 1; i >= 0; i--)
            {
                if (now < dueTicks[i])
                {
                    continue;
                }

                IntVec3 cell = cells[i];
                ThingDef wreck = wrecks[i];
                dueTicks.RemoveAt(i);
                cells.RemoveAt(i);
                wrecks.RemoveAt(i);

                if (cell.InBounds(map) && !cell.Fogged(map))
                {
                    Skyfaller? incoming = SkyfallerMaker.SpawnSkyfaller(
                        EngineTestAccidentFx.WreckIncomingDef,
                        wreck,
                        cell,
                        map);
                    if (incoming != null)
                    {
                        // 信跟下落物同一 tick 出现，不等落地：玩家有整个下落时间把镜头挪到落点。
                        AerospaceNotices.EngineCrash(cell, map);
                    }
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref dueTicks, "dmsnfEngineFallTicks", LookMode.Value);
            Scribe_Collections.Look(ref cells, "dmsnfEngineFallCells", LookMode.Value);
            Scribe_Collections.Look(ref wrecks, "dmsnfEngineFallWrecks", LookMode.Def);

            if (dueTicks == null)
            {
                dueTicks = new List<int>();
            }

            if (cells == null)
            {
                cells = new List<IntVec3>();
            }

            if (wrecks == null)
            {
                wrecks = new List<ThingDef>();
            }
        }
    }
}
