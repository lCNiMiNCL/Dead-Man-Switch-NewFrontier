using RimWorld;
using Verse;

namespace DMSNF.MechCharger
{
    /// <summary>
    /// 充电站专用容器组件。
    /// 在原版 <see cref="CompThingContainer"/> 基础上补充“容器被清空后同步污染进度”的处理：
    /// - 游戏内正常搬运清空：仅在污染进度已满时清零，未满进度保留；
    /// - 建筑 DeSpawn/卸载/拆除：沿用原版先把 wasteProduced 物化成垃圾包的逻辑，
    ///   随后清空容器时同步清零，避免迷你化/重新安装后残留进度重复生成垃圾。
    /// </summary>
    public class CompMechChargerContainer : CompThingContainer
    {
        private readonly MechChargerContainerState containerState = new MechChargerContainerState();

        public override void CompTick()
        {
            base.CompTick();

            bool hasContents = innerContainer.Any;
            if (parent is Building_MechCharger charger && HarmonyPatches_MechCharger.WasteProducedRef != null)
            {
                if (containerState.Update(hasContents, HarmonyPatches_MechCharger.WasteProducedRef(charger), Props.stackLimit))
                {
                    HarmonyPatches_MechCharger.WasteProducedRef(charger) = 0f;
                }
            }
            else
            {
                // 即使拿不到 wasteProduced，也继续维护“上一 tick 是否有内容”的状态。
                containerState.Update(hasContents, 0f, 1f);
            }
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);

            containerState.Reset();

            if (mode == DestroyMode.WillReplace)
            {
                return;
            }

            if (!(parent is Building_MechCharger charger) || charger.BeingTransportedOnGravship)
            {
                return;
            }

            if (HarmonyPatches_MechCharger.WasteProducedRef != null)
            {
                HarmonyPatches_MechCharger.WasteProducedRef(charger) = 0f;
            }
        }
    }
}
