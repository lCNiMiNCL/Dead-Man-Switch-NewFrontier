using Verse;

namespace DMSNF
{
    /// <summary>
    /// 轨道网格投影 Comp 的共同生命周期。
    ///
    /// 轨道建筑本身不实现功能，只负责把"方向 / 站点 / 道岔 / 充电"这些权威配置投影到
    /// <see cref="MapComponent_RailCommands"/>；机械体读的始终是网格，不认建筑。
    ///
    /// 本基类只处理时机：
    /// - 生成 / 跨图落图：<see cref="ProjectToGrid"/>；
    /// - 销毁 / 跨图搬离：<see cref="ClearFromGrid"/>。
    /// 子类只关心"写什么 / 擦什么"，不用再各写一份 spawn / despawn / swapMap。
    /// </summary>
    public abstract class CompRailGridProjector : ThingComp
    {
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            ProjectToGrid();
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            ClearFromGrid(map);
        }

        // 跨地图搬移（例如 Odyssey 的搬运/上舰）：先从旧图擦掉，落到新图再写。
        public override void PreSwapMap()
        {
            base.PreSwapMap();
            ClearFromGrid(parent.Map);
        }

        public override void PostSwapMap()
        {
            base.PostSwapMap();
            ProjectToGrid();
        }

        /// <summary>重建地图运行时，让子类把权威配置重新投影到网格。</summary>
        internal void ReapplyToGrid()
        {
            ProjectToGrid();
        }

        protected abstract void ProjectToGrid();

        protected abstract void ClearFromGrid(Map? map);
    }
}
