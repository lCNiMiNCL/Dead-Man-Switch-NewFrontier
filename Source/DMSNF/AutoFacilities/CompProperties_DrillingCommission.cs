using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 自动燃料钻井的“开工调试期”参数：建成后先需要一批钻探材料（钢铁），
    /// 材料补齐后再钻探若干游戏日，期间不产出。全部完成才允许正常产出。
    /// </summary>
    public class CompProperties_DrillingCommission : CompProperties
    {
        // 建成后需要搬运到位的钻探材料数量（钢铁）。
        public int requiredSteel = 100;

        // 钻探期时长（tick）。60000 tick = 1 游戏日，默认 3 天。
        public int drillingTicks = 180000;

        // 钻探期是否需要蓄能有电（复用同建筑的 CompPowerBuffer.AllowWork）。
        public bool requirePowerDuringDrilling = true;

        // 钻探完成时是否把产出组件的下一批倒计时重置为完整周期。
        public bool resetSpawnerOnComplete = true;

        // 需求条/进度条在地图上的位置（相对建筑绘制原点）与尺寸。
        public Vector3 barOffset = new Vector3(-0.5f, 0.18f, 0.15f);
        public Vector2 barSize = new Vector2(0.9f, 0.055f);

        public CompProperties_DrillingCommission()
        {
            compClass = typeof(CompDrillingCommission);
        }
    }
}
