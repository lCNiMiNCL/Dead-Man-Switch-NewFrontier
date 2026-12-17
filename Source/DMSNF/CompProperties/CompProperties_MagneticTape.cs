using RimWorld;
using Verse;

namespace DMSNF
{
    public class CompProperties_MagneticTape : CompProperties_UseEffect
    {
        /// <summary>注入当前研究项目的研究进度点数。</summary>
        public float researchPoints = 2000f;
        /// <summary>有合格研究项目时使用者获得的智识经验。</summary>
        public float intellectualXp = 2000f;
        /// <summary>无合格研究项目时使用者获得的兜底智识经验。</summary>
        public float fallbackIntellectualXp = 2500f;
        /// <summary>可作用的最高科技水平（太空时代及以下）。</summary>
        public TechLevel maxTechLevel = TechLevel.Spacer;

        public CompProperties_MagneticTape()
        {
            compClass = typeof(CompUseEffectMagneticTape);
        }
    }
}
