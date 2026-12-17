using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMS.NF.Retrofit.Harmony
{
    /// <summary>
    /// Harmony补丁 - 改造系统对工作台的影响
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HarmonyPatches_Retrofit
    {
        static HarmonyPatches_Retrofit()
        {
            var harmony = new HarmonyLib.Harmony("DMS.NF.Retrofit");

            // 启动期构建燃料效率 Prefix 的 Def 集合与倍率，避免首次 ConsumeFuel 时扫描 DefDatabase。
            Patch_CompRefuelable_FuelEfficiency.EnsureCaches();

            // 勿对 ExecutingAssembly 再 PatchAll：DMSNF.AutoMiner 已对全程序集 PatchAll 一次。
            // 重复注册会使同一方法上叠加多份 Transpiler（如 QuestNode_Root_PollutionDump），运行期 InvalidProgramException。

            // DMS_Operate 实际使用 Fortified.WorkGiver_DoAutonomousBill（非 WorkGiver_Scanner），由于已作为前置引入，直接 typeof
            var fortType = typeof(Fortified.WorkGiver_DoAutonomousBill);
            var jobOnThing = AccessTools.Method(fortType, "JobOnThing");
            if (jobOnThing != null)
            {
                harmony.Patch(jobOnThing, new HarmonyMethod(typeof(Patch_Fortified_DoAutonomousBill_RequireRetrofit), nameof(Patch_Fortified_DoAutonomousBill_RequireRetrofit.Prefix)));
                harmony.Patch(jobOnThing, postfix: new HarmonyMethod(typeof(Patch_Fortified_DoAutonomousBill_FinishSkillRequirement), nameof(Patch_Fortified_DoAutonomousBill_FinishSkillRequirement.JobOnThingPostfix)));
            }
            var hasJobOnThing = AccessTools.Method(fortType, "HasJobOnThing");
            if (hasJobOnThing != null)
            {
                harmony.Patch(hasJobOnThing, new HarmonyMethod(typeof(Patch_Fortified_DoAutonomousBill_RequireRetrofit), nameof(Patch_Fortified_DoAutonomousBill_RequireRetrofit.HasJobPrefix)));
                harmony.Patch(hasJobOnThing, postfix: new HarmonyMethod(typeof(Patch_Fortified_DoAutonomousBill_FinishSkillRequirement), nameof(Patch_Fortified_DoAutonomousBill_FinishSkillRequirement.HasJobOnThingPostfix)));
            }

            // 对「做清单」的拦截：HasJobOnThing/JobOnThing 在基类 WorkGiver_Scanner 上声明，只能对声明类型打补丁。
            // 改为只 patch WorkGiver_Scanner 一次，在 Prefix 内根据 __instance.def.fixedBillGiverDefs 与 __instance 类型判断是否拦截（排除 DMS_Operate）。
            PatchWorkGiver_Scanner_BlockDoBillOnRetrofittedBenches(harmony);

            // Fortified.Building_WorkTableAutonomous 重写了 Tick() 但未调用 base.Tick()，导致 TickInterval() 从未执行，curWorkAmount 不减少。
            // 不调用 base.Tick()（易触发整条继承链与组件逻辑导致卡死），改为在 Prefix 中仅调用 TickInterval(1)。
            PatchFortified_WorkTableAutonomous_TickInterval(harmony);

            // 改造带来的耗电分工作/空闲两档：在 Fortified 设置完 PowerOutput 后再减去改造的 work/idle 偏移。
            PatchFortified_WorkTableAutonomous_RetrofitPower(harmony);

            // 仅当已安装自动化改装时，可自动化工作台才允许链接 DMS_MachineCabinet；未改装时不可链接。
            PatchCompAffectedByFacilities_DMSMachineCabinetRequireRetrofit(harmony);

            // 已安装变频驱动改造时，工作台才可链接城塞变压器（FT_transformer）；否则拒绝链接。
            PatchCompAffectedByFacilities_TransformerRequireVFD(harmony);

            // 新游戏/读档开始前清空跨档静态缓存，避免旧 Thing 强引用和残留条目。
            PatchGameClearCaches_ResetAutomationCache(harmony);
        }

        private static void PatchCompAffectedByFacilities_TransformerRequireVFD(HarmonyLib.Harmony harmony)
        {
            var compType = typeof(RimWorld.CompAffectedByFacilities);
            var canLinkTo = AccessTools.Method(compType, "CanLinkTo");
            var isValidFacility = AccessTools.Method(compType, "IsValidFacilityForMe");
            if (canLinkTo != null)
                harmony.Patch(canLinkTo, prefix: new HarmonyMethod(typeof(Patch_CompAffectedByFacilities_TransformerRequireVFD), nameof(Patch_CompAffectedByFacilities_TransformerRequireVFD.CanLinkToPrefix)));
            if (isValidFacility != null)
                harmony.Patch(isValidFacility, prefix: new HarmonyMethod(typeof(Patch_CompAffectedByFacilities_TransformerRequireVFD), nameof(Patch_CompAffectedByFacilities_TransformerRequireVFD.IsValidFacilityForMePrefix)));
        }

        private static void PatchCompAffectedByFacilities_DMSMachineCabinetRequireRetrofit(HarmonyLib.Harmony harmony)
        {
            var compType = typeof(RimWorld.CompAffectedByFacilities);
            var canLinkTo = AccessTools.Method(compType, "CanLinkTo");
            var isValidFacility = AccessTools.Method(compType, "IsValidFacilityForMe");
            if (canLinkTo != null)
                harmony.Patch(canLinkTo, prefix: new HarmonyMethod(typeof(Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit), nameof(Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit.CanLinkToPrefix)));
            if (isValidFacility != null)
                harmony.Patch(isValidFacility, prefix: new HarmonyMethod(typeof(Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit), nameof(Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit.IsValidFacilityForMePrefix)));
        }

        private static void PatchGameClearCaches_ResetAutomationCache(HarmonyLib.Harmony harmony)
        {
            var clearCaches = AccessTools.Method(typeof(Game), nameof(Game.ClearCaches));
            if (clearCaches == null)
            {
                Log.Warning("[DMSNF] Failed to resolve Game.ClearCaches; AutomatableBenches lifecycle reset skipped.");
                return;
            }

            harmony.Patch(clearCaches, postfix: new HarmonyMethod(typeof(Patch_Game_ClearCaches_ResetAutomatableBenches), nameof(Patch_Game_ClearCaches_ResetAutomatableBenches.Postfix)));
        }

        private static void PatchFortified_WorkTableAutonomous_RetrofitPower(HarmonyLib.Harmony harmony)
        {
            var autonomousType = typeof(Fortified.Building_WorkTableAutonomous);
            var tickMethod = AccessTools.Method(autonomousType, "Tick");
            var tickRareMethod = AccessTools.Method(autonomousType, "TickRare");
            var cancelMethod = AccessTools.Method(autonomousType, "Cancel");
            if (tickMethod != null)
                harmony.Patch(tickMethod, postfix: new HarmonyMethod(typeof(Patch_Fortified_WorkTableAutonomous_RetrofitPower), nameof(Patch_Fortified_WorkTableAutonomous_RetrofitPower.Tick_Postfix)));
            if (tickRareMethod != null)
                harmony.Patch(tickRareMethod, postfix: new HarmonyMethod(typeof(Patch_Fortified_WorkTableAutonomous_RetrofitPower), nameof(Patch_Fortified_WorkTableAutonomous_RetrofitPower.TickRare_Postfix)));
            if (cancelMethod != null)
                harmony.Patch(cancelMethod, postfix: new HarmonyMethod(typeof(Patch_Fortified_WorkTableAutonomous_RetrofitPower), nameof(Patch_Fortified_WorkTableAutonomous_RetrofitPower.Cancel_Postfix)));
        }

        private static void PatchFortified_WorkTableAutonomous_TickInterval(HarmonyLib.Harmony harmony)
        {
            var autonomousType = typeof(Fortified.Building_WorkTableAutonomous);
            var tickMethod = AccessTools.Method(autonomousType, "Tick");
            if (tickMethod == null)
            {
                Log.Error("[DMSNF] Retrofit: Fortified.Building_WorkTableAutonomous.Tick not found; automated workbench tick progression patch skipped.");
                return;
            }

            var tickIntervalMethod = AccessTools.Method(autonomousType, "TickInterval");
            if (tickIntervalMethod == null)
            {
                Log.Error("[DMSNF] Retrofit: Fortified.Building_WorkTableAutonomous.TickInterval not found; automated workbenches will not progress.");
                return;
            }

            try
            {
                Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalAction =
                    AccessTools.MethodDelegate<Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalDelegate>(tickIntervalMethod);
            }
            catch (Exception ex)
            {
                Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalAction = null!;
                Log.Error("[DMSNF] Retrofit: failed to bind Fortified TickInterval delegate; automated workbenches will not progress. " + ex);
                return;
            }

            if (Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalAction == null)
            {
                Log.Error("[DMSNF] Retrofit: Fortified TickInterval delegate resolved to null; automated workbenches will not progress.");
                return;
            }

            harmony.Patch(tickMethod, new HarmonyMethod(typeof(Patch_Fortified_WorkTableAutonomous_TickCallBase), nameof(Patch_Fortified_WorkTableAutonomous_TickCallBase.Prefix)));
        }

        private static void PatchWorkGiver_Scanner_BlockDoBillOnRetrofittedBenches(HarmonyLib.Harmony harmony)
        {
            var scannerType = typeof(RimWorld.WorkGiver_Scanner);
            var prefixJob = new HarmonyMethod(typeof(Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted), nameof(Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted.JobOnThingPrefix));
            var prefixHasJob = new HarmonyMethod(typeof(Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted), nameof(Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted.HasJobOnThingPrefix));

            var jobOnThing = AccessTools.Method(scannerType, "JobOnThing");
            if (jobOnThing != null)
                harmony.Patch(jobOnThing, prefixJob);
            var hasJobOnThing = AccessTools.Method(scannerType, "HasJobOnThing");
            if (hasJobOnThing != null)
                harmony.Patch(hasJobOnThing, prefixHasJob);
        }
    }

    /// <summary>
    /// 当「可进行自动化改装」的工作台（如机械加工台、精密装配台、FT_TableConcreteMixer 等）已安装自动化改装时，拦截原版「做清单」任务；
    /// 补丁打在 WorkGiver_Scanner 上，Prefix 内根据 __instance 判断：仅当 giver 的 fixedBillGiverDefs 包含该工作台且不是 DMS_Operate 时才拦截。
    /// </summary>
    public static class Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted
    {
        public static bool JobOnThingPrefix(WorkGiver __instance, Pawn pawn, Thing t, bool forced, ref Job __result)
        {
            if (!ShouldBlockThisGiverForBench(__instance, t))
                return true;
            __result = null!;
            return false;
        }

        public static bool HasJobOnThingPrefix(WorkGiver __instance, Pawn pawn, Thing t, bool forced, ref bool __result)
        {
            if (!ShouldBlockThisGiverForBench(__instance, t))
                return true;
            __result = false;
            return false;
        }

        /// <summary>仅当目标工作台应被拦截且当前 giver 是「针对该台的做清单类」且非 DMS_Operate 时返回 true。</summary>
        private static bool ShouldBlockThisGiverForBench(WorkGiver giver, Thing t)
        {
            if (!DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(t))
                return false;
            if (giver?.def == null)
                return false;
            if (giver.def.fixedBillGiverDefs == null || !giver.def.fixedBillGiverDefs.Contains(t.def))
                return false;
            
            // 已硬引用 Fortified
            if (giver is Fortified.WorkGiver_DoAutonomousBill)
                return false; // 不拦截 DMS_Operate
            
            return true;
        }
    }

    /// <summary>
    /// Fortified.Building_WorkTableAutonomous 重写 Tick() 时未调用 base.Tick()，导致 TickInterval() 不执行、curWorkAmount 不减少。
    /// 未安装自动化改造时 Prefix 返回 false，跳过 Fortified 原方法体（省掉高频 Effecter 等）。
    /// Harmony 约定：Prefix 返回 false 仅跳过「原方法」，已注册的 Postfix 仍会执行——故 <see cref="Patch_Fortified_WorkTableAutonomous_RetrofitPower.Tick_Postfix"/> 仍会修正耗电；勿误以为 return false 会整段短路而删除或绕过 Postfix。
    /// TickInterval 通过 <see cref="AccessTools.MethodDelegate"/> 缓存为 <see cref="TickIntervalAction"/>，避免反射 Invoke。
    /// </summary>
    public static class Patch_Fortified_WorkTableAutonomous_TickCallBase
    {
        public delegate void TickIntervalDelegate(Fortified.Building_WorkTableAutonomous instance, int delta);
        public static TickIntervalDelegate TickIntervalAction = null!;

        /// <summary>
        /// 在 Fortified 原 Tick 前手动补一次 TickInterval(1)，再放行原方法（return true）。
        /// <para>外部不变量：Fortified.Building_WorkTableAutonomous.Tick 自身不得调用 TickInterval/TickIntervalAction，
        /// 否则 curWorkAmount 每 tick 双扣、产出翻倍。当前捆绑的 Libs/Fortified/Fortified.dll 满足该不变量；
        /// 升级 Fortified 后必须回归验证工作台产出速率（例如计时观察 10 秒内产出量）。
        /// 可选加固：在 Prefix 首次执行时用 MethodBase.GetMethodBody().GetILAsByteArray() 扫描 Tick 的 IL，
        /// 若检测到指向 TickInterval 的 call/callvirt 则不再手动调用，避免双扣。</para>
        /// </summary>
        public static bool Prefix(Fortified.Building_WorkTableAutonomous __instance)
        {
            bool hasAuto = DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(__instance);
            
            if (hasAuto)
            {
                if (TickIntervalAction != null)
                {
                    TickIntervalAction(__instance, 1);
                }
                else
                {
                    Log.ErrorOnce(
                        "[DMSNF] Retrofit: automation retrofit is installed but TickIntervalAction is null; automated workbenches will not progress.",
                        88421731);
                }

                return true; // 允许执行 Fortified 的高频特效与电力逻辑
            }
            else
            {
                // Prefix false：不执行 Fortified.Tick() 原方法；Harmony 仍会跑同一目标方法上的 Postfix（RetrofitPower.Tick_Postfix），电力由此补齐。
                return false;
            }
        }
    }

    /// <summary>
    /// 改造带来的耗电分工作/空闲两档：在 Fortified 设置完 PowerOutput 后，再减去 CompRetrofittable 的 factor 乘数偏移。
    /// 采用绝对值赋值，防止每次 Tick 累加导致无限扣除电力。
    /// </summary>
    public static class Patch_Fortified_WorkTableAutonomous_RetrofitPower
    {
        private static bool HasAutomationRetrofit(CompRetrofittable retrofitComp)
        {
            if (retrofitComp == null)
                return false;

            var automationDef = DMS_Operate_AutomationRetrofitHelper.GetAutomationDef();
            return automationDef != null && retrofitComp.HasRetrofit(automationDef);
        }

        private static void ApplyRetrofitPower(Fortified.Building_WorkTableAutonomous bench, bool isWorking)
        {
            if (bench == null || bench.Power == null)
                return;
            var retrofitComp = bench.GetComp<CompRetrofittable>();
            if (retrofitComp == null)
                return;

            // 安装自动化改装后，空闲耗电为 0W。
            // 该规则优先于任何其它改装耗电叠加项（包括 fixedOffset）。
            if (!isWorking && HasAutomationRetrofit(retrofitComp))
            {
                bench.Power.PowerOutput = 0f;
                return;
            }
            
            // 获取固定耗电增加值
            float fixedOffset = retrofitComp.GetPowerConsumptionOffset();
            
            // 获取乘数
            float workFactor = retrofitComp.GetPowerConsumptionFactorWork();
            float idleFactor = retrofitComp.GetPowerConsumptionFactorIdle();
            
            float basePower = isWorking ? bench.Power.Props.PowerConsumption : bench.Power.Props.idlePowerDraw;
            
            // 计算最终耗电量：基础值 + 基础值 * 乘数 + 绝对偏移值
            // 例如：原版待机 50W，idleFactor = -0.5，则乘数带来的变动是 -25W，加上基础 50W，最终为 25W。
            // 注意这里 basePower 从 Props 中读取的都是正数，所以乘数也是基于正数计算
            float factorModifier = isWorking ? (basePower * workFactor) : (basePower * idleFactor);
            float finalPower = basePower + factorModifier + fixedOffset;
            
            // 如果最终功耗被减到小于0，强行设为0，或者你允许它变成发电机？这里一般不允许。
            if (finalPower < 0f) finalPower = 0f;
            
            // 绝对值锁死当前应有的电力输出，防止任何无限累加。向外供电用负数。
            bench.Power.PowerOutput = -finalPower;
        }

        public static void Tick_Postfix(Fortified.Building_WorkTableAutonomous __instance)
        {
            if (!__instance.Spawned) return;
            if (__instance.CompBreakdownable != null && __instance.CompBreakdownable.BrokenDown) return;
            // Fortified 仅在每 250 tick 时更新电力，我们也同步限制，避免性能浪费
            if (__instance.IsHashIntervalTick(250))
            {
                bool isWorking = __instance.activeBill != null && __instance.prepared;
                ApplyRetrofitPower(__instance, isWorking);
            }
        }

        public static void TickRare_Postfix(Fortified.Building_WorkTableAutonomous __instance)
        {
            bool isWorking = __instance.activeBill != null && __instance.curWorkAmount > 0f;
            ApplyRetrofitPower(__instance, isWorking);
        }

        public static void Cancel_Postfix(Fortified.Building_WorkTableAutonomous __instance)
        {
            ApplyRetrofitPower(__instance, false);
        }
    }

    /// <summary>
    /// 未安装时拦截并返回 null/false，殖民者只走原版 DoBill。
    /// 已安装自动化接口时对原版 WorkGiver_DoBill 做拦截，仅由 Operate 驱动半自动流程。
    /// </summary>
    public static class Patch_Fortified_DoAutonomousBill_RequireRetrofit
    {
        public static bool Prefix(WorkGiver __instance, Pawn pawn, Thing thing, bool forced, ref Job __result)
        {
            if (!DMS_Operate_AutomationRetrofitHelper.IsAutomatableBench(__instance, thing, out bool allowOperate))
                return true;
            if (!allowOperate)
            {
                __result = null!;
                return false;
            }
            return true;
        }

        public static bool HasJobPrefix(WorkGiver __instance, Pawn pawn, Thing t, bool forced, ref bool __result)
        {
            if (!DMS_Operate_AutomationRetrofitHelper.IsAutomatableBench(__instance, t, out bool allowOperate))
                return true;
            if (!allowOperate)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// 仅当殖民者满足当前清单的配方技能要求时，才允许接「完成」任务（FFF_FinishAutonomousBill），
    /// 从而保证自动化改装工作台产出的品质由高技能小人决定。
    /// 对「每一个已安装自动化改装」的工作台生效（由 AutomatableBenches 缓存判定，含机械加工台、精密装配台、FT_TableConcreteMixer 等）。
    /// </summary>
    public static class Patch_Fortified_DoAutonomousBill_FinishSkillRequirement
    {
        private static readonly string FinishJobDefName = "FFF_FinishAutonomousBill";

        public static void JobOnThingPostfix(Pawn pawn, Thing thing, ref Job __result)
        {
            if (__result == null || pawn == null || thing == null)
                return;
            if (__result.def?.defName != FinishJobDefName)
                return;
            if (!(thing is Fortified.Building_WorkTableAutonomous bench))
                return;
            if (!DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(bench))
                return;
            if (bench.activeBill?.recipe == null)
                return;
            if (bench.activeBill.recipe.PawnSatisfiesSkillRequirements(pawn))
                return;
            __result = null!;
        }

        public static void HasJobOnThingPostfix(Pawn pawn, Thing t, ref bool __result)
        {
            if (!__result || pawn == null || t == null)
                return;
            if (!(t is Fortified.Building_WorkTableAutonomous bench))
                return;
            if (!DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(bench))
                return;
            // 只有「完成」分支才需要技能检查：已有 activeBill 且 !prepared 表示等待有人来按完成
            if (bench.activeBill == null || bench.prepared)
                return;
            if (bench.activeBill.recipe.PawnSatisfiesSkillRequirements(pawn))
                return;
            __result = false;
        }
    }

    /// <summary>
    /// 新游戏/读档时清空运行期自动化缓存。
    /// <para>Game.ClearCaches 在 InitNewGame/LoadGame 的早期、map/thing 生成前调用，因此这里清空后
    /// 会由后续 PostSpawnSetup / RecacheStats 重新填充。用 Maps.Count == 0 做护栏，避免其他模组在
    /// 游戏中途调用 ClearCaches 时误清。</para>
    /// </summary>
    internal static class Patch_Game_ClearCaches_ResetAutomatableBenches
    {
        public static void Postfix()
        {
            if (Current.Game == null || Current.Game.Maps.Count == 0)
            {
                DMS_Operate_AutomationRetrofitHelper.Reset();
            }
        }
    }

    /// <summary>CompAffectedByFacilities 链接类 Prefix 共用：applies 命中且 parent 未满足 allow 时强制拒绝。</summary>
    internal static class CompAffectedByFacilities_LinkGate
    {
        public static bool PrefixDenyUnlessAllowed(
            RimWorld.CompAffectedByFacilities __instance,
            Thing facility,
            Func<RimWorld.CompAffectedByFacilities, Thing, bool> applies,
            Func<Thing, bool> parentAllowsLink,
            ref bool __result)
        {
            if (!applies(__instance, facility))
                return true;
            if (__instance.parent != null && parentAllowsLink(__instance.parent))
                return true;
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// 仅当工作台已安装自动化改装时，才允许其与 DMS_MachineCabinet 形成链接；未改装时 CanLinkTo / IsValidFacilityForMe 返回 false，无法链接或维持链接。
    /// 性能：用 ThingDef 引用与 HashSet 判定，避免在可能被 GetStatOffset/Relink 等调用的路径上做字符串比较；AutomatableBenches.Contains 为 O(1)。
    /// </summary>
    public static class Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit
    {
        public static bool CanLinkToPrefix(RimWorld.CompAffectedByFacilities __instance, Thing facility, ref bool __result)
        {
            return CompAffectedByFacilities_LinkGate.PrefixDenyUnlessAllowed(
                __instance,
                facility,
                Applies,
                DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill,
                ref __result);
        }

        public static bool IsValidFacilityForMePrefix(RimWorld.CompAffectedByFacilities __instance, Thing facility, ref bool __result)
        {
            return CompAffectedByFacilities_LinkGate.PrefixDenyUnlessAllowed(
                __instance,
                facility,
                Applies,
                DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill,
                ref __result);
        }

        private static bool Applies(RimWorld.CompAffectedByFacilities comp, Thing facility)
        {
            if (comp?.parent?.def == null || facility?.def == null)
                return false;
            ThingDef cabinetDef = DMS_Operate_AutomationRetrofitHelper.GetMachineCabinetDef();
            if (cabinetDef == null || facility.def != cabinetDef)
                return false;
            return DMS_Operate_AutomationRetrofitHelper.IsAutomatableBenchDef(comp.parent.def);
        }
    }

    /// <summary>
    /// 仅当工作台已安装变频驱动改造时，才允许与城塞工业变压器（FT_transformer）链接；否则 CanLinkTo / IsValidFacilityForMe 为 false。
    /// FT_transformer 未加载时本补丁不生效。
    /// </summary>
    public static class Patch_CompAffectedByFacilities_TransformerRequireVFD
    {
        public static bool CanLinkToPrefix(RimWorld.CompAffectedByFacilities __instance, Thing facility, ref bool __result)
        {
            return CompAffectedByFacilities_LinkGate.PrefixDenyUnlessAllowed(
                __instance,
                facility,
                Applies,
                HasVfdRetrofit,
                ref __result);
        }

        public static bool IsValidFacilityForMePrefix(RimWorld.CompAffectedByFacilities __instance, Thing facility, ref bool __result)
        {
            return CompAffectedByFacilities_LinkGate.PrefixDenyUnlessAllowed(
                __instance,
                facility,
                Applies,
                HasVfdRetrofit,
                ref __result);
        }

        private static bool Applies(RimWorld.CompAffectedByFacilities comp, Thing facility)
        {
            if (comp?.parent?.def == null || facility?.def == null)
                return false;
            ThingDef transformerDef = DMS_Retrofit_TransformerLinkHelper.TransformerDef;
            if (transformerDef == null || facility.def != transformerDef)
                return false;
            var parentWithComps = comp.parent as ThingWithComps;
            return parentWithComps != null && parentWithComps.GetComp<CompRetrofittable>() != null;
        }

        private static bool HasVfdRetrofit(Thing bench)
        {
            var parentWithComps = bench as ThingWithComps;
            var comp = parentWithComps?.GetComp<CompRetrofittable>();
            var vfd = DMS_Retrofit_TransformerLinkHelper.VfdDef;
            if (comp == null || vfd == null)
                return false;
            return comp.HasRetrofit(vfd);
        }
    }

    /// <summary>变频驱动改造与城塞变压器（FT_transformer）链接：RetrofitDef / ThingDef 懒加载；变压器 Def 缺失时不影响运行。</summary>
    internal static class DMS_Retrofit_TransformerLinkHelper
    {
        private static RetrofitDef _vfdDef = null!;
        private static ThingDef _transformerDef = null!;
        private static bool _vfdDefResolved;
        private static bool _transformerDefResolved;

        public static RetrofitDef VfdDef
        {
            get
            {
                if (!_vfdDefResolved)
                {
                    _vfdDefResolved = true;
                    _vfdDef = DefDatabase<RetrofitDef>.GetNamedSilentFail("DMSNF_Retrofit_VFD");
                }

                return _vfdDef;
            }
        }

        public static ThingDef TransformerDef
        {
            get
            {
                if (!_transformerDefResolved)
                {
                    _transformerDefResolved = true;
                    _transformerDef = DefDatabase<ThingDef>.GetNamedSilentFail("FT_transformer");
                }

                return _transformerDef;
            }
        }
    }

    /// <summary>
    /// 可进行自动化改装的工作台：ThingDef 集合来自 <see cref="AutomatableWorkbenchSettingsDef"/>（defName DMSNF_AutomatableWorkbenchSettings）。
    /// 需与 Retrofit 补丁中的 Automatable capability、以及 <c>DMS_Operate</c> 的 <c>fixedBillGiverDefs</c> 保持一致。
    /// </summary>
    internal static class DMS_Operate_AutomationRetrofitHelper
    {
        private static HashSet<ThingDef> _automatableBenchDefs = null!;

        private static void EnsureAutomatableBenchDefs()
        {
            if (_automatableBenchDefs != null)
                return;
            _automatableBenchDefs = new HashSet<ThingDef>();
            var settings = DefDatabase<AutomatableWorkbenchSettingsDef>.GetNamedSilentFail("DMSNF_AutomatableWorkbenchSettings");
            if (settings?.automatableBenches == null)
                return;
            foreach (var d in settings.automatableBenches)
            {
                if (d != null)
                    _automatableBenchDefs.Add(d);
            }
        }

        private static HashSet<ThingDef> AutomatableBenchDefs
        {
            get
            {
                EnsureAutomatableBenchDefs();
                return _automatableBenchDefs;
            }
        }

        private static RetrofitDef _automationDef = null!;
        private static bool _automationDefResolved;

        /// <summary>解析并缓存自动化改装 Def；缺失时只解析一次，避免每次热路径重复查 DefDatabase。</summary>
        public static RetrofitDef GetAutomationDef()
        {
            if (!_automationDefResolved)
            {
                _automationDefResolved = true;
                _automationDef = DefDatabase<RetrofitDef>.GetNamedSilentFail("DMSNF_Retrofit_Automation");
            }

            return _automationDef;
        }

        /// <summary>
        /// 全局静态缓存：所有当前已安装自动化改装的工作台实例（任一符合 AutomatableWorkbenchSettings 的建筑安装改装后都会加入）。
        /// HashSet.Contains 为 O(1)，Tick 等热路径可安全调用。
        /// 必须使用引用相等，避免跨读档/重开游戏时 thingIDNumber + def 碰撞。
        /// </summary>
        public static HashSet<Thing> AutomatableBenches = new HashSet<Thing>(ThingReferenceComparer.Instance);

        /// <summary>
        /// 同步 <see cref="AutomatableBenches"/>；仅当成员集合实际变化时 <see cref="RimWorld.CompAffectedByFacilities.Notify_ThingChanged"/>。
        /// <returns>若已触发设施通知则为 true（<see cref="CompRetrofittable.RecacheStats"/> 可跳过末尾重复通知）。</returns>
        public static bool UpdateAutomationCache(CompRetrofittable comp)
        {
            var automationDef = GetAutomationDef();
            if (automationDef == null || comp?.parent == null)
                return false;

            bool hasAuto = comp.HasRetrofit(automationDef);
            bool membershipChanged;
            if (hasAuto)
                membershipChanged = AutomatableBenches.Add(comp.parent);
            else
                membershipChanged = AutomatableBenches.Remove(comp.parent);

            if (membershipChanged)
            {
                var facilityComp = comp.parent.GetComp<RimWorld.CompAffectedByFacilities>();
                if (facilityComp != null)
                    facilityComp.Notify_ThingChanged();
                return true;
            }

            return false;
        }

        /// <summary>建筑消失时从 <see cref="AutomatableBenches"/> 移除；不调用设施通知（地图会回收链接）。</summary>
        public static void RemoveFromCache(Thing t)
        {
            if (t != null)
            {
                AutomatableBenches.Remove(t);
            }
        }

        /// <summary>新游戏/读档开始前清空运行期缓存；由 Game.ClearCaches 钩子调用。</summary>
        public static void Reset()
        {
            AutomatableBenches.Clear();
        }

        /// <summary>DMS_MachineCabinet 的 ThingDef（懒加载，供设施链接判定与绘制过滤使用）。</summary>
        private static ThingDef _machineCabinetDef = null!;
        private static bool _machineCabinetDefResolved;

        public static ThingDef GetMachineCabinetDef()
        {
            if (!_machineCabinetDefResolved)
            {
                _machineCabinetDefResolved = true;
                _machineCabinetDef = DefDatabase<ThingDef>.GetNamedSilentFail("DMS_MachineCabinet");
            }

            return _machineCabinetDef;
        }

        /// <summary>是否为本模组管理的可自动化工作台 Def（设施链接等）。O(1) HashSet 查找。</summary>
        public static bool IsAutomatableBenchDef(ThingDef def)
        {
            return def != null && AutomatableBenchDefs.Contains(def);
        }

        /// <summary>
        /// 若目标是「可进行自动化改装」的工作台（见 AutomatableWorkbenchSettings），则 out allowOperate 表示是否允许操作（已装自动化改装才允许）；
        /// 否则返回 false（表示无需拦截）。使用 HashSet 判定 Def，无字符串比较。
        /// 用于 Fortified.WorkGiver_DoAutonomousBill 的 Prefix。
        /// </summary>
        public static bool IsAutomatableBench(WorkGiver giver, Thing t, out bool allowOperate)
        {
            allowOperate = true;
            if (t?.def == null || !(t is Building) || !AutomatableBenchDefs.Contains(t.def))
                return false;

            if (AutomatableBenches.Contains(t))
            {
                allowOperate = true;
                return true;
            }
            allowOperate = false;
            return true;
        }

        /// <summary>
        /// 若当前是 DMS_Operate 且目标是可进行自动化改装的工作台，则 out allowOperate 表示是否允许操作；
        /// 否则返回 false（表示无需拦截）。
        /// </summary>
        public static bool IsDmsOperateOnAutomatableBench(WorkGiver giver, Thing t, out bool allowOperate)
        {
            if (giver?.def == null || giver.def.defName != "DMS_Operate")
            {
                allowOperate = true;
                return false;
            }
            return IsAutomatableBench(giver, t, out allowOperate);
        }

        /// <summary>
        /// 当目标为「可进行自动化改装」的工作台且已安装自动化改装时，应拦截原版 DoBill（返回 true 表示需要拦截）。
        /// 用于 Patch_WorkGiver_DoBill_BlockWhenAutomatableRetrofitted 的 Prefix。
        /// </summary>
        public static bool ShouldBlockDoBill(Thing t)
        {
            return t != null && AutomatableBenches.Contains(t);
        }
    }
}
