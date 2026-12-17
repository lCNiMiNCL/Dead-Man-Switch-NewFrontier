using System.Collections.Generic;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 火箭重建配方数据类
    /// </summary>
    public class RocketRebuildCost
    {
        public int Tungsteel;
        public int Steel;
        public int Plasteel;
        public int Plasfiber;
        public int ComponentIndustrial;
        public int ComponentSpacer;
        public string TargetRocketDefName = null!;

        private static string LabelCapForResource(string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null)
                return defName;
            return def.LabelCap.Resolve();
        }

        private static void AppendPart(List<string> parts, int amount, string thingDefName)
        {
            if (amount <= 0)
                return;
            parts.Add($"{amount} {LabelCapForResource(thingDefName)}");
        }

        /// <summary>
        /// 获取指定回收物的重建配方
        /// </summary>
        public static RocketRebuildCost GetCost(string returnedDefName)
        {
            switch (returnedDefName)
            {
                case "DMSNF_Building_CV3R_Returned":
                    return new RocketRebuildCost
                    {
                        Tungsteel = 60,
                        Steel = 300,
                        Plasteel = 150,
                        Plasfiber = 30,
                        ComponentIndustrial = 3,
                        ComponentSpacer = 0,
                        TargetRocketDefName = "DMSNF_Building_CV3R"
                    };
                case "DMSNF_Building_CV8R_Returned":
                    return new RocketRebuildCost
                    {
                        Tungsteel = 90,
                        Steel = 200,
                        Plasteel = 280,
                        Plasfiber = 100,
                        ComponentIndustrial = 5,
                        ComponentSpacer = 1,
                        TargetRocketDefName = "DMSNF_Building_CV8R"
                    };
                case "DMSNF_Building_CV12R_Returned":
                    return new RocketRebuildCost
                    {
                        Tungsteel = 150,
                        Steel = 200,
                        Plasteel = 280,
                        Plasfiber = 100,
                        ComponentIndustrial = 8,
                        ComponentSpacer = 1,
                        TargetRocketDefName = "DMSNF_Building_CV12R"
                    };
                default:
                    return null!;
            }
        }

        /// <summary>
        /// 获取重建所需材料的描述文本
        /// </summary>
        public string GetDescription()
        {
            var parts = new List<string>();
            AppendPart(parts, Tungsteel, "Tungsteel");
            AppendPart(parts, Steel, "Steel");
            AppendPart(parts, Plasteel, "Plasteel");
            AppendPart(parts, Plasfiber, "Plasfiber");
            AppendPart(parts, ComponentIndustrial, "ComponentIndustrial");
            AppendPart(parts, ComponentSpacer, "ComponentSpacer");
            return string.Join(", ", parts);
        }
    }
}
