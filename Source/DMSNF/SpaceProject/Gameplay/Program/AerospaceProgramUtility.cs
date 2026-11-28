using Verse;
using DMSNF.SpaceProject;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 航天数据与活动记录的统一入口。后续发射、试车、再入、交会和深空任务代码应调用这里，
    /// 而不是直接改 GameComponent。
    /// </summary>
    public static class AerospaceProgramUtility
    {
        public static float CurrentData =>
            GameComponent_DMSNFAerospaceProgram.CompSafe?.AerospaceData ?? 0f;

        public static bool HasTestRecord(AerospaceActivityDef activity)
        {
            return GameComponent_DMSNFAerospaceProgram.CompSafe?.HasTestRecord(activity) == true;
        }

        public static int GetCompletionCount(AerospaceActivityDef activity)
        {
            return GameComponent_DMSNFAerospaceProgram.CompSafe?.GetCompletionCount(activity) ?? 0;
        }

        public static float AddData(float amount)
        {
            return GameComponent_DMSNFAerospaceProgram.CompSafe?.AddData(amount) ?? 0f;
        }

        /// <summary>
        /// 记录一次活动完成。首次完成会给全额数据并生成试验记录；
        /// 重复完成只给递减数据，不重复生成记录。
        /// </summary>
        public static float CompleteActivity(AerospaceActivityDef activity)
        {
            return GameComponent_DMSNFAerospaceProgram.CompSafe?.RegisterActivityCompletion(activity) ?? 0f;
        }

        /// <summary>试车台用：装药倍率直接乘在本次数据上。</summary>
        public static float CompleteActivity(AerospaceActivityDef activity, float rewardMultiplier)
        {
            return GameComponent_DMSNFAerospaceProgram.CompSafe?
                .RegisterActivityCompletion(activity, rewardMultiplier) ?? 0f;
        }

        public static float NotifyLaunchSuccess(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.LaunchSuccess);
        }

        public static float NotifyOrbitInsertion(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.OrbitInsertion);
        }

        public static float NotifyReentrySuccess(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.ReentrySuccess);
        }

        public static float NotifyEngineTestComplete(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.EngineTestComplete);
        }

        public static float NotifyRendezvousDockingComplete(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.RendezvousDockingComplete);
        }

        public static float NotifyDeepSpaceMissionComplete(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.DeepSpaceMissionComplete);
        }

        public static float NotifyRoutineSpaceOperation(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.RoutineSpaceOperation);
        }

        public static float NotifyShuttleFlight(AerospaceActivityDef activity)
        {
            return Notify(activity, AerospaceActivityTrigger.ShuttleFlight);
        }

        private static float Notify(AerospaceActivityDef activity, AerospaceActivityTrigger expectedTrigger)
        {
            if (activity == null)
            {
                return 0f;
            }

            if (activity.trigger != expectedTrigger)
            {
                Log.WarningOnce(
                    "[DMSNF] Aerospace activity '" + activity.defName + "' has trigger " + activity.trigger
                    + " but was reported as " + expectedTrigger + ".",
                    (activity.defName + expectedTrigger).GetHashCode());
                return 0f;
            }

            if (activity.researchPrerequisite != null && !activity.researchPrerequisite.IsFinished)
            {
                Log.WarningOnce(
                    "[DMSNF] Aerospace activity '" + activity.defName
                    + "' was reported before research '" + activity.researchPrerequisite.defName
                    + "' finished; ignored.",
                    (activity.defName + "research").GetHashCode());
                return 0f;
            }

            return CompleteActivity(activity);
        }
    }
}
