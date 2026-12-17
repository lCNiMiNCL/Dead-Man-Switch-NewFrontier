// =============================================================
// 原版/机械体兼容补丁
// =============================================================
/// <summary>
/// 让原版与机械体那一套认下我们这台机械体（河姆渡）的兼容补丁合集：
/// ①未完成品创建者的工作设置分支（机械族没有 workSettings）；
/// ②"仅限机械体"台账放行；
/// ③补挂电量需求（原版要求有机械师主体）；
/// ④技能要求按机械体自己的固定技能等级判定。
/// </summary>
using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 原版 Bill_ProductionWithUft.BoundWorker 的 getter 假定"未完成品的创建者"是个有工作设置的小人：
    ///   if (workTypeDef != null &amp;&amp; !creator.workSettings.WorkIsActive(workTypeDef))
    /// 而机械族（IsMechanoid）不启用 Pawn_WorkSettings，workSettings 为 null，于是读这条台账就抛
    /// NullReferenceException——不只做单流程，连工作台清单页（ITab_Bills → Bill.DoInterface → StatusString）都打不开。
    ///
    /// 这里补一个机械体分支：机械族没有"工作设置"这回事，按"该工作已启用"处理，直接返回创建者，
    /// 其余失效判定（倒地 / 被俘 / 已销毁 / 未生成）保持与 Vanilla 一致。
    /// 这样机械体既能创建未完成品，也能在被打断后由**同一个机械体**续做
    /// （原版只认 creator == 该工人，见 WorkGiver_DoBill.ClosestUnfinishedThingForBill），
    /// 别的工人不会抢（BoundWorker != 自己 → 跳过那条台账，继续看下一条）。
    /// </summary>
    [HarmonyPatch(typeof(Bill_ProductionWithUft), nameof(Bill_ProductionWithUft.BoundWorker), MethodType.Getter)]
    public static class Patch_Bill_ProductionWithUft_BoundWorker
    {
        public static bool Prefix(Bill_ProductionWithUft __instance, ref Pawn __result)
        {
            UnfinishedThing? uft = __instance.BoundUft;
            if (uft == null)
            {
                return true;
            }

            Pawn? creator = uft.Creator;
            if (creator == null || creator.workSettings != null)
            {
                // 没创建者、或创建者是小人：走原版逻辑
                return true;
            }

            // 机械体：复刻 Vanilla 的失效判定，但跳过"工作设置"这一项
            if (creator.Downed || creator.HostFaction != null || creator.Destroyed || !creator.Spawned)
            {
                __instance.ClearBoundUft();
                __result = null!;
                return false;
            }

            __result = creator;
            return false;
        }
    }

    /// <summary>
    /// 让"仅限机械体"的台账（`Bill.mechsOnly`）对脚本驱动的轨道机械体放行。
    ///
    /// 原版 Bill.PawnAllowedToStartAnew 里有一条：
    ///   if (this.mechsOnly &amp;&amp; !p.IsColonyMechPlayerControlled) return false;
    /// 而 IsColonyMechPlayerControlled 要求机械体挂着 CompOverseerSubject、且处于"已被机械师控制"状态。
    /// 本 mod 的轨道机械体刻意剥离了机械师体系（无带宽、不受控、不失控），所以永远不满足；
    /// 小人也不满足（这条要求的是机械体）——结果是标了"仅限机械体"的台账谁都做不了。
    ///
    /// 处理方式：只对"挂着 CompRailWorker 的机械体"，在调用原版判定的这段时间里**临时把 mechsOnly 置为 false**，
    /// 原版其余检查（工作台限制、奴隶限制、技能区间、机械师专属配方等）照常执行，判定后再还原。
    ///
    /// 为什么不直接改 Pawn.IsColonyMechPlayerControlled：它还被指挥范围（FloatMenuUtility）、
    /// 炮塔控制（CompTurretGun）、仇恨判定（GenHostility）、健康面板等十余处使用，
    /// 全局改成 true 会连带把"机械师指挥范围"检查启用，反而禁掉玩家对这台机械体的手动指挥。
    /// </summary>
    [HarmonyPatch(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew))]
    public static class Patch_Bill_PawnAllowedToStartAnew_MechsOnly
    {
        private static AccessTools.FieldRef<Bill, bool>? mechsOnlyRef;
        private static bool mechsOnlyRefResolved;

        public static void Prefix(Bill __instance, Pawn p, out bool __state)
        {
            __state = false;
            if (!__instance.MechsOnly || p == null || !p.RaceProps.IsMechanoid)
            {
                return;
            }

            if (p.GetComp<CompRailWorker>() == null)
            {
                return;
            }

            AccessTools.FieldRef<Bill, bool>? reference = GetMechsOnlyRef();
            if (reference == null)
            {
                return;
            }

            reference(__instance) = false;
            __state = true;
        }

        public static void Postfix(Bill __instance, bool __state)
        {
            if (!__state)
            {
                return;
            }

            if (mechsOnlyRef != null)
            {
                mechsOnlyRef(__instance) = true;
            }
        }

        private static AccessTools.FieldRef<Bill, bool>? GetMechsOnlyRef()
        {
            if (!mechsOnlyRefResolved)
            {
                mechsOnlyRefResolved = true;
                try
                {
                    mechsOnlyRef = AccessTools.FieldRefAccess<Bill, bool>("mechsOnly");
                }
                catch (Exception ex)
                {
                    Log.Warning("[DMSNF] Bill.mechsOnly FieldRefAccess failed; "
                        + "\"mechs only\" bills stay off-limits to rail drones: " + ex.Message);
                }
            }

            return mechsOnlyRef;
        }
    }

    /// <summary>
    /// 给河姆渡（以及将来任何装了 <see cref="CompRailRider"/> 的机械体）挂上电量需求。
    ///
    /// 原版 MechEnergy 这个 NeedDef 带了 &lt;playerMechsOnly&gt;true&lt;/playerMechsOnly&gt;，
    /// Pawn_NeedsTracker.ShouldHaveNeed 里的判定是：
    /// <code>
    /// nd.playerMechsOnly &amp;&amp; (!pawn.RaceProps.IsMechanoid || pawn.Faction != Faction.OfPlayer
    ///                            || pawn.OverseerSubject == null)
    /// </code>
    /// 我们当初**刻意摘掉了机械师主体**（`<comps Inherit="False">` 里剔除了 CompProperties_OverseerSubject），
    /// 于是 `pawn.OverseerSubject` 恒为 null，整条判定失败——机械体连"电量"这个需求都不会挂上，
    /// 表现就是"怎么调都还是没有电力需求"（不是电量不掉，是压根没有电量这一项）。
    ///
    /// 这里只补掉"缺机械师主体"这一条：凡是我们这套轨道系统的机械体，允许在没有主体的情况下也挂电量需求。
    /// **机械师体系本身仍然不碰**：不加主体 comp、不管控、不失控、不吃带宽，也不给原版机械充电站开绿灯。
    ///
    /// 其余会让原版拒绝挂需求的理由照旧生效：智能与发育阶段原版已经判过；机械族没有基因/特性/意识形态
    /// （那三条对它们恒为通过）；只剩"被 hediff 禁用需求"这条在这里再确认一次，避免别的 mod 用它压需求时被我们顶掉。
    /// </summary>
    [HarmonyPatch(typeof(Pawn_NeedsTracker), "ShouldHaveNeed")]
    internal static class HarmonyPatches_RailMechEnergyNeed
    {
        // ShouldHaveNeed 拿不到 pawn（Pawn_NeedsTracker.pawn 是私有的），按仓库惯例用 FieldRef 绑一次
        private static readonly AccessTools.FieldRef<Pawn_NeedsTracker, Pawn> PawnRef = BindPawnRef();

        // 电量的 NeedDef 不在 NeedDefOf 里（原版自己也不通过 DefOf 取它），按 defName 找一次并缓存；
        // 没装 Biotech 时找不到 → 直接不做任何事。
        private static NeedDef? mechEnergyDef;
        private static bool mechEnergyDefResolved;

        private static AccessTools.FieldRef<Pawn_NeedsTracker, Pawn> BindPawnRef()
        {
            try
            {
                return AccessTools.FieldRefAccess<Pawn_NeedsTracker, Pawn>("pawn");
            }
            catch
            {
                Log.Warning("[DMSNF] 轨道机械体电量需求：绑不到 Pawn_NeedsTracker.pawn，"
                    + "电量需求补挂已跳过（原版机械体不受影响）。");
                return null!;
            }
        }

        private static NeedDef? MechEnergyDef()
        {
            if (!mechEnergyDefResolved)
            {
                mechEnergyDef = DefDatabase<NeedDef>.GetNamedSilentFail("MechEnergy");
                mechEnergyDefResolved = true;
            }

            return mechEnergyDef;
        }

        private static void Postfix(Pawn_NeedsTracker __instance, NeedDef nd, ref bool __result)
        {
            if (__result || nd != MechEnergyDef() || PawnRef == null)
            {
                return;
            }

            Pawn pawn = PawnRef(__instance);
            if (pawn == null || !pawn.RaceProps.IsMechanoid || pawn.Faction != Faction.OfPlayer)
            {
                return;
            }

            // 只认我们这套系统的机械体；别的机械体（原版战力机械、别的 mod 的）继续按"要机械师主体"处理
            if (pawn.GetComp<CompRailRider>() == null)
            {
                return;
            }

            // 除"缺主体"之外的判定原样重跑一遍，免得把原版本该拒绝的情况（智能不够、阶段不符、被 hediff 禁用需求）也放行
            if (pawn.RaceProps.intelligence < nd.minIntelligence
                || !nd.developmentalStageFilter.Has(pawn.DevelopmentalStage)
                || pawn.health.hediffSet.DisablesNeed(nd))
            {
                return;
            }

            __result = true;

            if (pawn.needs != null && pawn.needs.TryGetNeed<Need_MechEnergy>() == null)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("补挂电量需求：" + pawn.LabelShortCap);
                }
            }
        }
    }

    /// <summary>
    /// 让轨道机械体按自己的固定技能等级通过配方的技能要求。
    ///
    /// 原版 `SkillRequirement.PawnSatisfies` 对机械体只有一条路：
    /// <code>
    /// pawn.IsColonyMechPlayerControlled
    ///     &amp;&amp; pawn.RaceProps.mechFixedSkillLevel >= this.minLevel
    ///     &amp;&amp; pawn.RaceProps.mechEnabledWorkTypes.Any(w => w.relevantSkills.Contains(this.skill))
    /// </code>
    /// 而机械族没有技能表（原版只给 Humanlike 建 `Pawn_SkillTracker`，`pawn.skills` 恒为 null），
    /// 第二条兜底分支也永远不成立。于是我们这台机械体：
    /// ①没被机械师控着（我们刻意剥离了机械师体系）、②`mechEnabledWorkTypes` 是空表
    /// ⇒ **任何带 `<skillRequirements>` 的配方都接不了**（工作台上显示"缺配料、技能不符"），
    /// 连本 mod 自己的配方（金属陶瓷 Crafting 2、钨钢块 Crafting 5、陶瓷 Crafting 4……）都做不了。
    ///
    /// 这里只补我们这套系统的机械体（带 <see cref="CompRailRider"/>）：直接拿它的固定技能等级
    /// （race 的 `mechFixedSkillLevel`，我们设成 20）对要求判定，跳过"被机械师控着 + 工作类型表"这两个
    /// 我们刻意不要的条件。别的机械体（原版战力机械、别的 mod 的）一律走原版逻辑，不受影响。
    ///
    /// 注意这个等级在原版里还兼管**产品品质**（`QualityUtility.GenerateQualityCreatedByPawn` 对机械体
    /// 直接取 `mechFixedSkillLevel` 当技能等级），所以设成 20 等于"20 级工匠的品质曲线"。
    /// 想只要门槛高、品质另算，得再补一处 QualityUtility 的补丁把两者拆开。
    /// </summary>
    [HarmonyPatch(typeof(SkillRequirement), nameof(SkillRequirement.PawnSatisfies))]
    internal static class HarmonyPatches_RailMechSkillGate
    {
        private static bool Prefix(SkillRequirement __instance, Pawn pawn, ref bool __result)
        {
            // 这是全游戏热路径：任何人对任何清单的技能要求检查都会进来
            // （每台台子 × 每张单 × 每个闲置小人每轮思考）。所以先做最便宜的判断，
            // 确认是机械族之后才去找我们自己的组件。
            if (pawn == null || !pawn.RaceProps.IsMechanoid || pawn.GetComp<CompRailRider>() == null)
            {
                return true;
            }

            __result = pawn.RaceProps.mechFixedSkillLevel >= __instance.minLevel;
            if (!__result)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("技能要求未过：" + pawn.LabelShortCap + " 固定技能 "
                    + pawn.RaceProps.mechFixedSkillLevel + " < 要求 " + __instance.minLevel);
                }
            }

            return false;
        }
    }

    /// <summary>
    /// 原版 bill UI 是否显示“仅机械体 / AnyMech”选项，由 <see cref="MechWorkUtility.AnyWorkMechCouldDo"/> 决定。
    /// 河姆渡没有 <c>mechEnabledWorkTypes</c>，原版可能隐藏该选项；这里对“工作台配方”补一个 rail mech 分支。
    /// 本补丁只负责让原版选项显示；实际能否执行仍由 <see cref="Bill.PawnAllowedToStartAnew"/> 与现有 MechsOnly 补丁决定。
    /// </summary>
    [HarmonyPatch(typeof(MechWorkUtility), nameof(MechWorkUtility.AnyWorkMechCouldDo))]
    public static class Patch_MechWorkUtility_AnyWorkMechCouldDo_Rail
    {
        public static bool Prefix(RecipeDef recipe, ref bool __result)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail("DMSNF_Mech_RailDrone") == null)
            {
                return true;
            }

            IEnumerable<ThingDef>? users = recipe?.AllRecipeUsers;
            if (users == null)
            {
                return true;
            }

            foreach (ThingDef def in users)
            {
                if (def?.thingClass != null && typeof(Building_WorkTable).IsAssignableFrom(def.thingClass))
                {
                    __result = true;
                    return false;
                }
            }

            return true;
        }
    }
}
