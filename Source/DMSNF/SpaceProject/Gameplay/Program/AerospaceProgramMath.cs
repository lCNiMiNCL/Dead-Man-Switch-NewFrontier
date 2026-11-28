using System;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 航天活动奖励的纯数学计算，便于独立测试。
    /// </summary>
    public static class AerospaceProgramMath
    {
        public static float CalculateCompletionReward(
            float firstCompletionData,
            float repeatDataMultiplier,
            int priorCompletions)
        {
            if (firstCompletionData <= 0f || priorCompletions < 0)
            {
                return 0f;
            }

            if (priorCompletions == 0)
            {
                return firstCompletionData;
            }

            double multiplier = Math.Clamp(repeatDataMultiplier, 0f, 0.999999f);
            return (float)(firstCompletionData * Math.Pow(multiplier, priorCompletions));
        }
    }
}
