// =============================================================
// 开发者菜单：轨道自动化完整演示
// =============================================================
/// <summary>
/// 「生成轨道自动化演示」的布局与搭建逻辑。
///
/// 刻意不用 <c>Sketch</c> / <c>PrefabDef</c>：这套演示不只要"摆建筑"，还要在 spawn 之后
/// 配道岔出口、绑定收料仓、往台子上加台账、生成机体——逐格 GenSpawn + 直接拿着 Thing 引用做后处理最直接。
///
/// 工作台固定为**切石桌**（原版普通工作台，走 <c>JobDriver_DoStagedBill</c> 路线，免电，岩石块 → 石砖）。
///
/// <b>半自动台（Fortified）不在本演示范围内</b>：那类台子（机械加工台等）由本模组补丁转成
/// <c>Fortified.Building_WorkTableAutonomous</c>，它的"自动化"必须由**玩家自己装「自动化改装」**来获得。
/// 装好之后河姆渡只会做"按按钮"那一趟（<c>JobDriver_OperateAutonomousBench</c> 检测到台子自己有自动化，
/// 就只喂料 + 开动 + 陪几秒，剩下的由台子自己跑完），不需要、也不应该由河姆渡替它一点点推进。
///
/// 环线（坐标为相对锚点，x 向东、z 向北）：
/// <code>
///   z= 4                       [电源]
///   z= 3                       [电源]      ← VanometricPowerCell 占 1×2
///   z= 2   ←   ←   ←   ←   ←   ←   ←   ←   ←   ←     （西行返回道）
///   z= 1     [料]     ↑支线   [仓]   [ 工作台 3×1 ]
///   z= 0   → [料 / 装] → [岔] → [卸] →  → [干] →  → [轨] →  →   ↑
///   z=-1     [料]                            [基站]
///         x= 0    1      2      3     4     5     6     7     8     9     10
/// </code>
///
/// 「料」= 三份原料，分别放在装货站自身格与它的正南 / 正北格：**每格只放一份**——
/// 空格子（没有 edifice）最多只允许 1 件物品（<c>IntVec3.GetMaxItemsAllowedInCell</c>），
/// 往同一格塞第二份会被系统挤到隔壁格去，机械体就捡不到了。
///
/// **道岔出口为什么三个都直行（踩过的坑）**：
/// ① 早期把"空手"配成走北侧支线：空手就拐进小环，而小环**不经过卸货站和干活地板**——仓里哪怕有料，
///    它也永远走不到工作台，表现就是"一直在左边转圈、不干活"。
/// ② 后来把"清单外（拿着不该收的东西）"配成走北侧支线：结果是拿着别的东西在小环上**无限空转**
///    （日志里反复刷 `分岔 输出 1 → North`），玩家看不出发生了什么。
/// 所以三个出口都直行：保证每圈都经过卸货站和干活地板。清单外的货会一直拿在手上，机械体因此
/// "跳过一次找活"停在原地——这是**看得见**的状态，把料拿走立刻恢复。
/// （北侧那条支线轨道仍然铺着，留给玩家手动改配出口做实验，见 ⑥ 的说明。）
/// </summary>
using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    internal static class RailDemoKit
    {
        /// <summary>整套结构（含环外电源位与南侧料位）的包围盒尺寸。</summary>
        public const int FootprintWidth = 11;

        public const int FootprintHeight = 6;

        /// <summary>包围盒最南一行相对锚点的偏移（环线本体仍在 z=0..2，南边多留一行放料）。</summary>
        private const int FootprintSouthOffset = -1;

        private const string TrackDefName = "DMSNF_RailTrack";
        private const string LoadDefName = "DMSNF_RailStation_Load";
        private const string UnloadDefName = "DMSNF_RailStation_Unload";
        private const string WorkDefName = "DMSNF_RailStation_Work";
        private const string BaseStationDefName = "DMSNF_RailBaseStation";
        private const string BranchDefName = "DMSNF_RailSwitch_Item";
        private const string ContainerDefName = "DMSNF_FeedContainer";
        private const string PowerDefName = "VanometricPowerCell";
        private const string MechKindDefName = "DMSNF_Mech_RailDrone";
        private const string BenchDefName = "TableStonecutter";
        private const string RecipeDefName = "Make_StoneBlocksAny";
        private const string MaterialDefName = "ChunkSandstone";
        private const string TungsteelDefName = "Tungsteel";
        private const string ComponentIndustrialDefName = "ComponentIndustrial";

        /// <summary>装货站旁放几份原料（每份 ≈ 一趟完整循环）。</summary>
        private const int MaterialCellCount = 3;

        /// <summary>最近一次生成用的工作台名（消息显示用；只在游戏线程读写）。</summary>
        public static string? LastBenchLabel { get; private set; }

        /// <summary>让整套结构大致以鼠标格为中心，并钳制到地图内。</summary>
        public static IntVec3 ClampAnchor(Map map, IntVec3 mouseCell)
        {
            int x = Mathf.Clamp(mouseCell.x - (FootprintWidth / 2), 0, map.Size.x - FootprintWidth);
            int minZ = -FootprintSouthOffset;
            int maxZ = map.Size.z - FootprintHeight - FootprintSouthOffset;
            int z = Mathf.Clamp(mouseCell.z - (FootprintHeight / 2), minZ, maxZ);
            return new IntVec3(x, 0, z);
        }

        /// <summary>
        /// 在锚点处搭一整套演示。失败时 <paramref name="error"/> 带一条可显示的原因。
        /// </summary>
        public static bool TryBuild(Map map, IntVec3 anchor, out string? error)
        {
            error = null;
            LastBenchLabel = null;

            List<string> missing = new List<string>();
            ThingDef? trackDef = ResolveThingDef(TrackDefName, missing);
            ThingDef? loadDef = ResolveThingDef(LoadDefName, missing);
            ThingDef? unloadDef = ResolveThingDef(UnloadDefName, missing);
            ThingDef? workDef = ResolveThingDef(WorkDefName, missing);
            ThingDef? baseStationDef = ResolveThingDef(BaseStationDefName, missing);
            ThingDef? branchDef = ResolveThingDef(BranchDefName, missing);
            ThingDef? benchDef = ResolveThingDef(BenchDefName, missing);
            ThingDef? containerDef = ResolveThingDef(ContainerDefName, missing);
            ThingDef? powerDef = ResolveThingDef(PowerDefName, missing);
            ThingDef? materialDef = ResolveThingDef(MaterialDefName, missing);
            ThingDef? tungsteelDef = ResolveThingDef(TungsteelDefName, missing);
            ThingDef? componentDef = ResolveThingDef(ComponentIndustrialDefName, missing);

            PawnKindDef? mechKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(MechKindDefName);
            if (mechKind == null)
            {
                missing.Add(MechKindDefName);
            }

            RecipeDef? recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(RecipeDefName);
            if (recipe == null)
            {
                missing.Add(RecipeDefName);
            }

            // 显式判空：既兜住"没装 DLC / 别的 mod 改过 def"，也让编译器确认下面用到的局部变量都非空
            if (missing.Count > 0
                || trackDef == null || loadDef == null || unloadDef == null || workDef == null
                || baseStationDef == null || branchDef == null || benchDef == null || containerDef == null
                || powerDef == null || materialDef == null || tungsteelDef == null || componentDef == null
                || mechKind == null || recipe == null)
            {
                Log.Warning("[DMSNF] 轨道自动化演示缺少 def：" + string.Join(", ", missing));
                error = "DMSNF_RailDemo_MissingDef".Translate().ToString();
                return false;
            }

            CellRect rect = new CellRect(anchor.x, anchor.z + FootprintSouthOffset, FootprintWidth, FootprintHeight);
            if (!rect.InBounds(map))
            {
                error = "DMSNF_RailDemo_OutOfBounds".Translate().ToString();
                return false;
            }

            IntVec3 At(int x, int z)
            {
                return new IntVec3(anchor.x + x, 0, anchor.z + z);
            }

            // ① 强制清空脚印：树、石头、散落物、旧建筑一律抹掉（用户要求"直接盖过去"）
            ClearFootprint(map, rect);

            // ② 电源先落地（切石桌不需要电；基站需要电，6 格内自动并网）
            SpawnBuilding(map, powerDef, At(8, 3), Rot4.North);

            // ③ 环线方向轨道：下沿东行 → 右侧北上 → 上沿西行 → 左侧南下
            SpawnBuilding(map, trackDef, At(0, 0), Rot4.East);
            SpawnBuilding(map, trackDef, At(4, 0), Rot4.East);
            SpawnBuilding(map, trackDef, At(6, 0), Rot4.East);
            SpawnBuilding(map, trackDef, At(7, 0), Rot4.East);
            SpawnBuilding(map, trackDef, At(9, 0), Rot4.East);
            SpawnBuilding(map, trackDef, At(10, 0), Rot4.North);
            SpawnBuilding(map, trackDef, At(10, 1), Rot4.North);
            SpawnBuilding(map, trackDef, At(10, 2), Rot4.West);
            for (int x = 1; x <= 9; x++)
            {
                SpawnBuilding(map, trackDef, At(x, 2), Rot4.West);
            }

            SpawnBuilding(map, trackDef, At(0, 2), Rot4.South);
            SpawnBuilding(map, trackDef, At(0, 1), Rot4.South);

            // 道岔的北侧支线：(2,0) → 北 → (2,1) → (2,2) 汇入上沿。
            // 演示里三个出口都直行、用不到它；留着是为了让玩家能手动把某个出口改到这条支线上做实验。
            SpawnBuilding(map, trackDef, At(2, 1), Rot4.North);

            // ④ 站点（站点用 inheritDirection，本身不带方向，无所谓朝向）＋基站停靠格
            ThingWithComps loadStation = SpawnBuilding(map, loadDef, At(1, 0), Rot4.North);
            ThingWithComps branchThing = SpawnBuilding(map, branchDef, At(2, 0), Rot4.North);
            SpawnBuilding(map, unloadDef, At(3, 0), Rot4.North);
            SpawnBuilding(map, workDef, At(5, 0), Rot4.North);
            SpawnBuilding(map, trackDef, At(8, 0), Rot4.East);

            // 基站取代旧充电节点：(8,-1) 朝北，InteractionCell = (8,0) 的这段轨道。
            ThingWithComps baseStation = SpawnBuilding(map, baseStationDef, At(8, -1), Rot4.North);

            // ⑤ 工作台（3×1，中心 (5,1)，交互格正好落在 (5,0) 的干活地板上）+ 收料仓
            ThingWithComps bench = SpawnBuilding(map, benchDef, At(5, 1), Rot4.North);
            ThingWithComps container = SpawnBuilding(map, containerDef, At(3, 1), Rot4.North);
            CompFeedContainer? primaryContainer = container.GetComp<CompFeedContainer>();
            primaryContainer?.BindTo(bench);
            if (primaryContainer != null)
            {
                primaryContainer.unloadPriority = 10;
            }

            // 第二个收料仓：只作为优先级对照，不绑台子；主仓满后河姆渡才往这里卸。
            ThingWithComps overflowContainer = SpawnBuilding(map, containerDef, At(3, -1), Rot4.North);
            CompFeedContainer? overflowFeed = overflowContainer.GetComp<CompFeedContainer>();
            if (overflowFeed != null)
            {
                overflowFeed.unloadPriority = 0;
            }

            // 装货站过滤演示：只捡本线路的砂岩块。
            CompRailLoadFilter? loadFilter = loadStation.GetComp<CompRailLoadFilter>();
            if (loadFilter != null)
            {
                loadFilter.FilterEnabled = true;
                loadFilter.Filter.SetAllow(materialDef, true);
            }

            // ⑥ 道岔：清单 = 本次原料
            //    三个出口都 → 东（直行），保证每一圈都经过卸货站和干活地板：
            //      ① 空手必须直行，否则拐进北侧支线会绕开干活地板（早期 bug，见类注释）；
            //      ② 清单外的货也直行——收料仓不收它，它就一直在手上，机械体停在原地"跳过一次找活"，
            //         看得见、把料拿走就好，比在北侧小环上空转强。
            //    （想让"清单外"绕开卸货站：把输出 1 改成 North 即可，北侧支线已经铺好了。）
            CompRailBranch? branch = branchThing.GetComp<CompRailBranch>();
            if (branch != null)
            {
                branch.ItemFilter.SetAllow(materialDef, true);
                branch.SetSlot(0, RailDirection.East);
                branch.SetSlot(1, RailDirection.East);
                branch.SetSlot(2, RailDirection.East);
            }

            // ⑦ 台账：标仅限机械体（免得殖民者抢单），常驻（往装货站旁再丢原料就能继续跑）
            if (bench is IBillGiver giver && giver.BillStack != null
                && BillUtility.MakeNewBill(recipe, null) is Bill_Production bill)
            {
                SetMechsOnly(bill);
                bill.repeatMode = BillRepeatModeDefOf.Forever;
                bill.repeatCount = MaterialCellCount;
                giver.BillStack.AddBill(bill);
            }

            // ⑧ 装货站三邻的原料：一格一份（空格子只允许 1 件物品，堆一起会被挤到隔壁格）
            IntVec3[] materialCells = { At(1, 0), At(1, 1), At(1, -1) };
            for (int i = 0; i < MaterialCellCount && i < materialCells.Length; i++)
            {
                Thing material = ThingMaker.MakeThing(materialDef);
                material.stackCount = 1;
                GenPlace.TryPlaceThing(material, materialCells[i], map, ThingPlaceMode.Direct);
            }

            // ⑨ 河姆渡（玩家阵营）：必须落在方向轨道上，站点是 inherit 的、没有"上一格方向"就永远不会动
            Pawn mech = PawnGenerator.GeneratePawn(mechKind, Faction.OfPlayer);
            GenSpawn.Spawn(mech, At(0, 0), map, Rot4.East, WipeMode.Vanish);
            CompRailUnitId? unitId = mech.GetComp<CompRailUnitId>();
            Comp_RailBaseStation? baseStationComp = baseStation.GetComp<Comp_RailBaseStation>();
            if (unitId != null)
            {
                unitId.UnitId = 1;
                unitId.SetHomeStation(baseStationComp);
            }

            // 基站输入仓预装一炉制造材料，进游戏即可直接点“开始制造”。
            if (baseStationComp != null)
            {
                FillContainer(baseStationComp.GetDirectlyHeldThings(), tungsteelDef, 75);
                FillContainer(baseStationComp.GetDirectlyHeldThings(), componentDef, 1);
            }

            // 选中它：配合选中时的路径预览，落地即可看到它这一圈会怎么走
            Find.Selector?.Select(mech);

            LastBenchLabel = bench.LabelShort;

            // 开发者模式下留一条自检：以后排查"演示没跑起来"先看这一行
            if (Prefs.DevMode)
            {
                IBillGiver? billGiver = bench as IBillGiver;
                Log.Message("[DMSNF] 轨道演示已生成 @ " + anchor
                    + "：台子=" + bench.LabelShort
                    + "，清单数=" + (billGiver?.BillStack?.Bills.Count.ToString() ?? "?")
                    + "，单据=" + recipe.label
                    + "，收料仓绑定=" + (CompFeedContainer.FindFor(bench) != null)
                    + "，装货过滤=" + (loadFilter != null && loadFilter.FilterEnabled)
                    + "，收料仓优先级=主10/备0"
                    + "，地面料=" + MaterialCellCount + " 份（" + materialDef.label + "）"
                    + "，基站=@" + baseStation.Position
                    + "（停靠格=@" + baseStation.InteractionCell + "，预装 75 Tungsteel + 1 ComponentIndustrial）"
                    + "，机械体=" + mech.LabelShortCap + "（归属基站）");
            }

            return true;
        }

        private static void FillContainer(ThingOwner owner, ThingDef def, int count)
        {
            int remaining = count;
            while (remaining > 0)
            {
                Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                int stack = Mathf.Min(remaining, thing.def.stackLimit);
                thing.stackCount = stack;
                int added = owner.TryAdd(thing, stack, true);
                remaining -= added;
                if (added <= 0)
                {
                    break;
                }
            }
        }

        private static ThingDef? ResolveThingDef(string defName, List<string> missing)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                missing.Add(defName);
            }

            return def;
        }

        /// <summary>脚印内除 Pawn 以外的东西全部销毁（强制盖过去）。</summary>
        private static void ClearFootprint(Map map, CellRect rect)
        {
            foreach (IntVec3 cell in rect)
            {
                List<Thing> things = map.thingGrid.ThingsListAt(cell);
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    Thing thing = things[i];
                    if (thing.Destroyed || thing is Pawn)
                    {
                        continue;
                    }

                    thing.Destroy(DestroyMode.Vanish);
                }
            }
        }

        /// <summary>
        /// 强制落一座建筑：走 Thing 重载而不是 ThingDef 重载——后者会过 <c>CanSpawnAt</c>（地形承载
        /// / 交互格站立 / 不挡交互格），演示地形未必满足，失败时直接返回 null；这里就是"开发者随便放"。
        /// </summary>
        private static ThingWithComps SpawnBuilding(Map map, ThingDef def, IntVec3 cell, Rot4 rot)
        {
            ThingDef? stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
            Thing thing = ThingMaker.MakeThing(def, stuff);
            GenSpawn.Spawn(thing, cell, map, rot, WipeMode.Vanish);

            // 归玩家阵营：不然不进 map.listerBuildings.allBuildingsColonist（收料仓反查、玩家工具、
            // 自动家园区、拆除归属全都不认），看起来就是"别人家的建筑"
            thing.SetFaction(Faction.OfPlayer);
            return (ThingWithComps)thing;
        }

        // Bill.mechsOnly 是私有字段、MechsOnly 属性只读，原版 UI 之外没有公开写入口；
        // 这里按仓库既有做法（Patch_Bill_PawnAllowedToStartAnew_MechsOnly）用 FieldRef 写它。
        private static AccessTools.FieldRef<Bill, bool>? mechsOnlyRef;

        private static void SetMechsOnly(Bill bill)
        {
            try
            {
                mechsOnlyRef ??= AccessTools.FieldRefAccess<Bill, bool>("mechsOnly");
                mechsOnlyRef(bill) = true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[DMSNF] 轨道演示：台账设「仅限机械体」失败（殖民者可能抢单）：" + ex.Message, 51731235);
            }
        }
    }
}
