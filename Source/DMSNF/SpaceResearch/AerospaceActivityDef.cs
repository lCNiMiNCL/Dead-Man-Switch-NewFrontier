using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 航天活动/专项试验的数据来源类型。
    /// 目前游戏侧只约定六类正式事件；常规任务和穿梭机飞行是额外的数据来源。
    /// </summary>
    public enum AerospaceActivityTrigger
    {
        None = 0,
        LaunchSuccess = 1,
        OrbitInsertion = 2,
        ReentrySuccess = 3,
        EngineTestComplete = 4,
        RendezvousDockingComplete = 5,
        DeepSpaceMissionComplete = 6,
        RoutineSpaceOperation = 7,
        ShuttleFlight = 8
    }

    /// <summary>
    /// 活动由谁产生。
    /// TestStand：DMSNF 试车台可以开始、需要研究员执行的工作。
    /// External：真实发射/飞行事件，由 PFL（或原版穿梭机）在成功路径调用
    /// <see cref="AerospaceProgramUtility"/> 记录，DMSNF 不提供“点按钮完成”的入口。
    /// </summary>
    public enum AerospaceActivitySource
    {
        External = 0,
        TestStand = 1
    }

    /// <summary>
    /// 航天活动定义。专项试验会生成对应试验记录；常规活动和穿梭机飞行只提供数据。
    /// </summary>
    public class AerospaceActivityDef : Def
    {
        public AerospaceActivityTrigger trigger = AerospaceActivityTrigger.None;

        /// <summary>活动来源；决定是否能在试车台上开始。</summary>
        public AerospaceActivitySource source = AerospaceActivitySource.External;

        /// <summary>首次完成是否生成一条对应试验记录。</summary>
        public bool grantsTestRecord = true;

        /// <summary>首次完成时获得的航天数据。</summary>
        public float firstCompletionData = 0f;

        /// <summary>重复完成时的数据倍率。第 n 次重复奖励按 multiplier^n 递减。</summary>
        public float repeatDataMultiplier = 0.5f;

        /// <summary>开始该活动所需的研究项目；为空表示无前置研究。</summary>
        public ResearchProjectDef? researchPrerequisite;

        /// <summary>在试车台开始该活动时消耗的化合燃料。</summary>
        public int fuelCost = 0;

        /// <summary>在试车台点火时消耗的钢（整备用料）。固定值，不随装药缩放。</summary>
        public int steelCost = 0;

        /// <summary>在试车台点火时消耗的零部件（整备用料）。固定值，不随装药缩放。</summary>
        public int componentCost = 0;

        /// <summary>在试车台开始该活动所需的研究工作量（100% 研究速度下的 tick 数）。</summary>
        public int workAmount = 0;

        /// <summary>试车进行中每秒注入附近房间的热量；0 表示不注热（原版 heater 21，蒸汽间歇泉 120）。</summary>
        public float testStandHeatPerSecond = 0f;

        /// <summary>热浪与灼伤半径（格）；0 表示不做环境影响。</summary>
        public float testStandHeatRadius = 0f;

        /// <summary>半径中心的每秒燃烧伤害，按距离线性衰减到 0；0 表示不灼伤生物。</summary>
        public float testStandBurnDamagePerSecond = 0f;

        /// <summary>
        /// 灼伤半径（格，按 8 邻格算）；0 表示不灼伤。与注热半径分开：
        /// 注热可以穿墙灌进房间，灼伤只烧紧贴台体、且能直接看到的人。
        /// </summary>
        public float testStandBurnRadius = 0f;

        /// <summary>注热的目标温度（°C）；0 表示不设上限。到顶后不再继续升温。</summary>
        public float testStandHeatTargetTemperature = 0f;

        /// <summary>试车浓烟强度（1.0 ≈ 每 tick 0.2 团）；0 表示不冒烟。</summary>
        public float testStandSmokeIntensity = 0f;

        /// <summary>试车烟雾的着色（原版 Smoke 贴图按此着色，用来区分化学/电推进/热核）。</summary>
        public Color testStandSmokeColor = new Color(0.86f, 0.88f, 0.9f);

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }

            if (trigger == AerospaceActivityTrigger.None)
            {
                yield return "trigger is None";
            }

            if (firstCompletionData < 0f)
            {
                yield return "firstCompletionData must not be negative";
            }

            if (repeatDataMultiplier < 0f || repeatDataMultiplier >= 1f)
            {
                yield return "repeatDataMultiplier must be in [0, 1)";
            }

            if (fuelCost < 0)
            {
                yield return "fuelCost must not be negative";
            }

            if (steelCost < 0)
            {
                yield return "steelCost must not be negative";
            }

            if (componentCost < 0)
            {
                yield return "componentCost must not be negative";
            }

            if (workAmount < 0)
            {
                yield return "workAmount must not be negative";
            }

            if (source == AerospaceActivitySource.TestStand && workAmount <= 0)
            {
                yield return "test-stand activity must define a positive workAmount";
            }

            if (source == AerospaceActivitySource.External
                && (fuelCost != 0 || workAmount != 0 || steelCost != 0 || componentCost != 0))
            {
                yield return "external activity must not define fuelCost, workAmount, steelCost or componentCost";
            }

            if (testStandHeatPerSecond < 0f)
            {
                yield return "testStandHeatPerSecond must not be negative";
            }

            if (testStandHeatRadius < 0f)
            {
                yield return "testStandHeatRadius must not be negative";
            }

            if (testStandBurnDamagePerSecond < 0f)
            {
                yield return "testStandBurnDamagePerSecond must not be negative";
            }

            if (testStandBurnRadius < 0f)
            {
                yield return "testStandBurnRadius must not be negative";
            }

            if (testStandHeatTargetTemperature < 0f)
            {
                yield return "testStandHeatTargetTemperature must not be negative";
            }

            if (testStandSmokeIntensity < 0f)
            {
                yield return "testStandSmokeIntensity must not be negative";
            }

            if (source == AerospaceActivitySource.External
                && (testStandHeatPerSecond != 0f
                    || testStandHeatRadius != 0f
                    || testStandBurnDamagePerSecond != 0f
                    || testStandBurnRadius != 0f
                    || testStandHeatTargetTemperature != 0f
                    || testStandSmokeIntensity != 0f))
            {
                yield return "external activity must not define testStand hazard fields";
            }

            if (researchPrerequisite == null && source == AerospaceActivitySource.TestStand)
            {
                yield return "test-stand activity must define a researchPrerequisite";
            }
        }
    }
}
