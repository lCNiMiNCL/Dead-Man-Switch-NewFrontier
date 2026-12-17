using System.Collections.Generic;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// DMSNF 地图组件：维护带 <see cref="CompRetrofittable"/> 的建筑运行时注册表与待安装/待卸载集合（不存档）。
    /// </summary>
    public class MapComponent_DMSNF : MapComponent
    {
        /// <summary>可改造建筑集合（运行时，不存档；遍历顺序未定义）</summary>
        public HashSet<Thing> Retrofittables = new HashSet<Thing>(ThingReferenceComparer.Instance);

        /// <summary>有待安装改造的建筑集合（运行时，不存档）</summary>
        public HashSet<Thing> PendingInstall = new HashSet<Thing>(ThingReferenceComparer.Instance);

        /// <summary>有待卸载改造的建筑集合（运行时，不存档）</summary>
        public HashSet<Thing> PendingUninstall = new HashSet<Thing>(ThingReferenceComparer.Instance);

        public MapComponent_DMSNF(Map map) : base(map)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // 运行时集合不保存；建筑会在 PostSpawnSetup 或 MapInject 重建时重新注册。
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            EnsureCollections();
        }

        /// <summary>
        /// 按地图当前 Thing 列表重建运行时集合。
        /// 仅用于地图组件是后来注入（老存档）或需要做一致性修复的场合。
        /// </summary>
        public void RebuildRuntimeCaches()
        {
            EnsureCollections();
            Retrofittables.Clear();
            PendingInstall.Clear();
            PendingUninstall.Clear();

            if (map?.listerThings?.AllThings == null)
                return;

            var allThings = map.listerThings.AllThings;
            for (int i = 0; i < allThings.Count; i++)
            {
                if (!(allThings[i] is ThingWithComps thing))
                    continue;

                var comp = thing.GetComp<CompRetrofittable>();
                if (comp == null)
                    continue;

                Retrofittables.Add(thing);
                SyncPendingWork(comp);
            }
        }

        /// <summary>按建筑当前 Retrofit 状态同步待安装 / 待卸载集合。</summary>
        public void SyncPendingWork(CompRetrofittable comp)
        {
            if (comp?.parent == null)
                return;

            EnsureCollections();

            if (comp.NeedsRetrofit)
                PendingInstall.Add(comp.parent);
            else
                PendingInstall.Remove(comp.parent);

            if (comp.NeedsUninstall)
                PendingUninstall.Add(comp.parent);
            else
                PendingUninstall.Remove(comp.parent);
        }

        /// <summary>建筑从地图消失时，从待办集合移除。</summary>
        public void RemoveFromPendingWork(Thing t)
        {
            if (t == null)
                return;

            EnsureCollections();
            PendingInstall.Remove(t);
            PendingUninstall.Remove(t);
        }

        private void EnsureCollections()
        {
            if (Retrofittables == null)
                Retrofittables = new HashSet<Thing>(ThingReferenceComparer.Instance);
            if (PendingInstall == null)
                PendingInstall = new HashSet<Thing>(ThingReferenceComparer.Instance);
            if (PendingUninstall == null)
                PendingUninstall = new HashSet<Thing>(ThingReferenceComparer.Instance);
        }
    }
}
