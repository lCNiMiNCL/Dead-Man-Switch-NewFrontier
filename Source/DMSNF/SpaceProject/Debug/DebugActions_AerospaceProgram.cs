using LudeonTK;
using Verse;
using DMSNF.SpaceProject.Program;

namespace DMSNF.SpaceProject
{
    /// <summary>
    /// 开发者菜单：航天数据/试验记录的补数据入口。仅用于测试，不影响正常玩法。
    /// </summary>
    internal static class DebugActions_AerospaceProgram
    {
        [DebugAction("DMSNF", "DMSNF: 航天数据 +1000", false, false, false, false, false, 0, false,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void AddAerospaceData()
        {
            GameComponent_DMSNFAerospaceProgram? component = GameComponent_DMSNFAerospaceProgram.CompSafe;
            if (component == null)
            {
                Log.Warning("[DMSNF] 航天计划组件未加载，无法加数据。");
                return;
            }

            component.DebugAddData(1000f);
            Log.Message("[DMSNF] 航天数据 +1000，当前 " + component.AerospaceData.ToString("0") + "。");
        }

        [DebugAction("DMSNF", "DMSNF: 授予全部试验记录", false, false, false, false, false, 0, false,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void GrantAllAerospaceRecords()
        {
            GameComponent_DMSNFAerospaceProgram? component = GameComponent_DMSNFAerospaceProgram.CompSafe;
            if (component == null)
            {
                Log.Warning("[DMSNF] 航天计划组件未加载，无法授予记录。");
                return;
            }

            component.DebugGrantAllRecords();
            Log.Message("[DMSNF] 已授予全部试验记录。");
        }

        [DebugAction("DMSNF", "DMSNF: 清空航天计划状态", false, false, false, false, false, 0, false,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ResetAerospaceProgram()
        {
            GameComponent_DMSNFAerospaceProgram? component = GameComponent_DMSNFAerospaceProgram.CompSafe;
            if (component == null)
            {
                Log.Warning("[DMSNF] 航天计划组件未加载，无法清空。");
                return;
            }

            component.DebugReset();
            Log.Message("[DMSNF] 航天数据与试验记录已清空。");
        }
    }
}
