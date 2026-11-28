using RimWorld;
using Verse;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 试车台左上角消息与信件的唯一出口。
    /// 只承担状态迁移：加注完成、取消准备、事故。窗口开着时不发消息，避免同一信息说两遍。
    /// </summary>
    internal static class AerospaceNotices
    {
        /// <summary>加注完成。</summary>
        internal static void FuelLoaded(Thing stand, TaggedString activityLabel)
        {
            if (stand == null || DialogOpen())
            {
                return;
            }

            Messages.Message(
                "DMSNF_Notice_FuelLoaded".Translate(activityLabel),
                new LookTargets(stand),
                MessageTypeDefOf.TaskCompletion,
                historical: false);
        }

        /// <summary>玩家取消准备。</summary>
        internal static void StagingCancelled(Thing stand)
        {
            if (stand == null || DialogOpen())
            {
                return;
            }

            Messages.Message(
                "DMSNF_Notice_StagingCancelled".Translate(stand.LabelShort),
                new LookTargets(stand),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }

        /// <summary>事故：写信，只写事件本身。</summary>
        internal static void Accident(Thing stand, TaggedString activityLabel, EngineTestAccidentType type)
        {
            if (stand == null)
            {
                return;
            }

            string suffix = AccidentSuffix(type);
            Find.LetterStack.ReceiveLetter(
                "DMSNF_Notice_AccidentLabel".Translate(suffix),
                "DMSNF_Notice_AccidentText".Translate(stand.LabelShort, suffix),
                LetterDefOf.NegativeEvent,
                new LookTargets(stand));
        }

        /// <summary>
        /// 发动机坠落警告：在下落物出现的同一 tick 就发，不等落地——玩家有整个下落时间把镜头挪到落点。
        /// LookTargets 是落点格，点信即跳过去（此刻那块地还空着，残骸要过几秒才砸下来）。
        /// </summary>
        internal static void EngineCrash(IntVec3 cell, Map map)
        {
            Find.LetterStack.ReceiveLetter(
                "DMSNF_Notice_EngineCrashLabel".Translate(),
                "DMSNF_Notice_EngineCrashText".Translate(),
                LetterDefOf.NegativeEvent,
                new LookTargets(cell, map));
        }

        private static string AccidentSuffix(EngineTestAccidentType type)
        {
            switch (type)
            {
                case EngineTestAccidentType.Fire:
                    return "DMSNF_Notice_AccidentFire".Translate().ToString();
                case EngineTestAccidentType.Explosion:
                    return "DMSNF_Notice_AccidentExplosion".Translate().ToString();
                default:
                    return "DMSNF_Notice_AccidentSeparation".Translate().ToString();
            }
        }

        private static bool DialogOpen()
        {
            return Find.WindowStack != null && Find.WindowStack.IsOpen<Dialog_EngineTestStand>();
        }
    }
}
