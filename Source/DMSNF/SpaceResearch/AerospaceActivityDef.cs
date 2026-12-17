using System.Collections.Generic;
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
    /// 航天活动定义。专项试验会生成对应试验记录；常规活动和穿梭机飞行只提供数据。
    /// </summary>
    public class AerospaceActivityDef : Def
    {
        public AerospaceActivityTrigger trigger = AerospaceActivityTrigger.None;

        /// <summary>首次完成是否生成一条对应试验记录。</summary>
        public bool grantsTestRecord = true;

        /// <summary>首次完成时获得的航天数据。</summary>
        public float firstCompletionData = 0f;

        /// <summary>重复完成时的数据倍率。第 n 次重复奖励按 multiplier^n 递减。</summary>
        public float repeatDataMultiplier = 0.5f;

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
        }
    }
}
