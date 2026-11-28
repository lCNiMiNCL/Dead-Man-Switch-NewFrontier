using System.Linq;
using RimWorld;
using Verse;

namespace DMSNF.SpaceProject.LaunchComplex
{
    /// <summary>
    /// 大型发射台：实现 <see cref="INotifyLaunchableLaunch"/>，发射瞬间由 <see cref="MapComponent_DMSNFLaunchBlastFX"/> 调度特效。
    /// </summary>
    public class Building_DMSNFLaunchPadL : Building, INotifyLaunchableLaunch
    {
        public void Notify_LaunchableLaunched(CompLaunchable launchable)
        {
            if (!Spawned)
            {
                return;
            }

            MapComponent_DMSNFLaunchBlastFX? fx = Map.components.OfType<MapComponent_DMSNFLaunchBlastFX>().FirstOrDefault();
            fx?.ScheduleBlast(this);
        }
    }
}
