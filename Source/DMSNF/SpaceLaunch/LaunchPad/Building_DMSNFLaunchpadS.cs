using System.Linq;
using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 小型发射台：实现 <see cref="INotifyLaunchableLaunch"/>，供油对象离陆时触发径向爆发特效。
    /// </summary>
    public class Building_DMSNFLaunchpadS : Building, INotifyLaunchableLaunch
    {
        public void Notify_LaunchableLaunched(CompLaunchable launchable)
        {
            // 禁止在此读取 launchable.Refuelable：TryLaunch 在调用本方法前已 Destroy 运输舱/火箭，
            // Refuelable → FuelingPortSource → FuelingPortGiverAtFuelingPortCell 会在 parent.Map==null 时 NRE。
            // 原版仅在 refuelable.parent 为本建筑且实现 INotifyLaunchableLaunch 时才会调到此处。
            if (!Spawned)
            {
                return;
            }

            MapComponent_DMSNFLaunchBlastFX? fx = Map.components.OfType<MapComponent_DMSNFLaunchBlastFX>().FirstOrDefault();
            fx?.ScheduleBlast(this);
            RocketBoosterReturnUtility.TrySpawnReturnedBooster(this, launchable);
        }
    }
}
