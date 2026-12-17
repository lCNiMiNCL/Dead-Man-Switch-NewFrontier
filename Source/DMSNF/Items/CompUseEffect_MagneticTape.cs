using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 磁带使用效果：当前研究项目科技水平不高于太空时代时，注入研究进度并提供智识经验；
    /// 否则仅提供兜底智识经验（磁带不浪费）。
    /// </summary>
    public class CompUseEffectMagneticTape : CompUseEffect
    {
        public CompProperties_MagneticTape Props => (CompProperties_MagneticTape)props;

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            ResearchProjectDef proj = Find.ResearchManager.GetProject(null);
            if (proj != null && proj.techLevel <= Props.maxTechLevel)
            {
                Find.ResearchManager.AddProgress(proj, Props.researchPoints, usedBy);
                usedBy.skills.Learn(SkillDefOf.Intellectual, Props.intellectualXp, true, true);
                Messages.Message(
                    "DMSNF_MagneticTape_Used".Translate(
                        proj.LabelCap,
                        Props.researchPoints.ToString("0"),
                        usedBy.LabelShort,
                        Props.intellectualXp.ToString("0")),
                    usedBy,
                    MessageTypeDefOf.PositiveEvent,
                    true);
            }
            else
            {
                usedBy.skills.Learn(SkillDefOf.Intellectual, Props.fallbackIntellectualXp, true, true);
                Messages.Message(
                    "DMSNF_MagneticTape_UsedFallback".Translate(
                        usedBy.LabelShort,
                        Props.fallbackIntellectualXp.ToString("0")),
                    usedBy,
                    MessageTypeDefOf.PositiveEvent,
                    true);
            }
        }
    }
}
