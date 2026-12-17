using System.Linq;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 单一 RecipeDef 只能使用一种 IngredientValueGetter（见 Verse.RecipeDef）。
    /// IngredientValueGetter_Nutrition 对不可食用物品返回 0，混合了培养皿/菌株与生食的配方会无法正确扣料。
    /// 本类：可贡献营养的食物按 StatDefOf.Nutrition 计；其余物品按每单位 1 计（与 Volume 对非 stuff 的常见效果一致）。
    /// </summary>
    public class IngredientValueGetter_NutritionOrUnit : IngredientValueGetter
    {
        public override float ValuePerUnitOf(ThingDef t)
        {
            if (t.IsNutritionGivingIngestible)
            {
                return t.GetStatValueAbstract(StatDefOf.Nutrition);
            }
            return 1f;
        }

        public override string BillRequirementsDescription(RecipeDef r, IngredientCount ing)
        {
            if (ing.filter.AllowedThingDefs.Any(td => td.IsNutritionGivingIngestible))
            {
                return ing.GetBaseCount() + "x " + "BillNutrition".Translate() + " (" + ing.filter.Summary + ")";
            }
            return ing.GetBaseCount() + "x " + ing.filter.Summary;
        }
    }
}
