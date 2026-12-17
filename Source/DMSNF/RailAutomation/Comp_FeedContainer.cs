// =============================================================
// 收料仓
// =============================================================
/// <summary>
/// 收料仓：带过滤的缓冲＋它的进料过滤设置窗口。
/// </summary>
using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class CompProperties_FeedContainer : CompProperties
    {
        // 可绑定的工作台半径（格）
        public float bindRadius = 4f;

        // 容器总容量（单位数）
        public int capacity = 500;

        public CompProperties_FeedContainer()
        {
            compClass = typeof(CompFeedContainer);
        }
    }

    /// <summary>
    /// 收料仓：轨道机械体的卸货目标，可以绑定 4 格半径内的多台工作台；
    /// 同一台工作台也可以由多个收料仓一起供料。
    /// 它只是**带过滤的缓冲**：机械体把料卸进来；干活地板上的机械体开工时（JobDriver_DoStagedBill）
    /// 直接从仓里取走这张单需要的配料，不搬运、也不去地图上找料。
    /// 独立建筑意味着它可以摆在轨道旁边、再绑定远处的工作台——不必紧贴台子。
    /// </summary>
    public class CompFeedContainer : ThingComp, IThingHolder
    {
        private ThingOwner<Thing> innerContainer;
        private List<Thing> boundBenches = new List<Thing>();

        /// <summary>卸货优先级：数字越大越优先接收；同优先级按邻接扫描顺序。</summary>
        public int unloadPriority;

        /// <summary>
        /// 进料过滤白名单：物品种类 + 该种类的库存上限，可加多条。
        /// **空列表 = 不过滤**（收下所有东西），这样旧存档里的仓行为不变。
        /// </summary>
        public List<ThingDefCountClass> allowedItems = new List<ThingDefCountClass>();

        public CompProperties_FeedContainer Props => (CompProperties_FeedContainer)props;

        public IReadOnlyList<Thing> BoundBenches
        {
            get
            {
                PruneBoundBenches();
                return boundBenches;
            }
        }

        public Thing? BoundBench => BoundBenches.Count > 0 ? BoundBenches[0] : null;

        public bool IsBoundTo(Thing? bench)
        {
            if (bench == null)
            {
                return false;
            }

            PruneBoundBenches();
            return boundBenches.Contains(bench);
        }

        private void PruneBoundBenches()
        {
            MapComponent_RailCommands? railComp = parent?.Map?.GetComponent<MapComponent_RailCommands>();
            for (int i = boundBenches.Count - 1; i >= 0; i--)
            {
                Thing? bench = boundBenches[i];
                if (bench == null || bench.Destroyed || !bench.Spawned)
                {
                    if (bench != null)
                    {
                        railComp?.UnregisterContainer(bench, this);
                    }

                    boundBenches.RemoveAt(i);
                }
            }
        }

        public CompFeedContainer()
        {
            innerContainer = new ThingOwner<Thing>(this, false, LookMode.Deep);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return innerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, innerContainer);
        }

        public int TotalStored
        {
            get
            {
                int total = 0;
                for (int i = 0; i < innerContainer.Count; i++)
                {
                    total += innerContainer[i].stackCount;
                }

                return total;
            }
        }

        public int SpaceLeft => Mathf.Max(0, Props.capacity - TotalStored);

        /// <summary>该种类当前存量。</summary>
        public int StoredOf(ThingDef def)
        {
            int total = 0;
            for (int i = 0; i < innerContainer.Count; i++)
            {
                if (innerContainer[i].def == def)
                {
                    total += innerContainer[i].stackCount;
                }
            }

            return total;
        }

        public ThingDefCountClass? EntryFor(ThingDef def)
        {
            for (int i = 0; i < allowedItems.Count; i++)
            {
                if (allowedItems[i].thingDef == def)
                {
                    return allowedItems[i];
                }
            }

            return null;
        }

        /// <summary>这个种类还能收多少：受总容量与"该种类库存上限"双重限制。</summary>
        public int SpaceLeftFor(ThingDef def)
        {
            if (allowedItems.Count == 0)
            {
                return SpaceLeft;
            }

            ThingDefCountClass? entry = EntryFor(def);
            if (entry == null)
            {
                return 0;
            }

            return Mathf.Min(SpaceLeft, Mathf.Max(0, entry.count - StoredOf(def)));
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
            Scribe_Collections.Look(ref boundBenches, "boundBenches", LookMode.Reference);
            Scribe_Values.Look(ref unloadPriority, "unloadPriority", 0);
            Scribe_Collections.Look(ref allowedItems, "allowedItems", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (innerContainer == null)
                {
                    innerContainer = new ThingOwner<Thing>(this, false, LookMode.Deep);
                }

                if (boundBenches == null)
                {
                    boundBenches = new List<Thing>();
                }

                if (allowedItems == null)
                {
                    allowedItems = new List<ThingDefCountClass>();
                }
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            if (respawningAfterLoad)
            {
                // 读档时建筑按 def.size.Magnitude 从小到大 spawn：1x1 收料仓可能先于 3x1 工作台 spawn。
                // 此时 PruneBoundBenches() 会把“尚未 spawn 的有效工作台”误判为失效并永久解绑。
                // 延迟到 PostMapInit()：那时所有建筑都已 spawn，绑定解析也已完成。
                return;
            }

            RebuildBindingCache();
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            RebuildBindingCache();
        }

        private void RebuildBindingCache()
        {
            // 反查表不存盘，读档后按收料仓自己保存的绑定关系重建。
            PruneBoundBenches();

            MapComponent_RailCommands? railComp = parent.Map?.GetComponent<MapComponent_RailCommands>();
            for (int i = 0; i < boundBenches.Count; i++)
            {
                railComp?.RegisterContainer(boundBenches[i], this);
            }
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            UnbindAll(map);
            IntVec3 pos = parent.PositionHeld;
            if (mode != DestroyMode.WillReplace && map != null && pos.IsValid && innerContainer.Any)
            {
                innerContainer.TryDropAll(pos, map, ThingPlaceMode.Near, null, null, true);
            }
        }

        /// <summary>
        /// 选中收料仓时，画一条到已绑定工作台的连线。
        /// </summary>
        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            try
            {
                if (!parent.Spawned)
                {
                    return;
                }

                IReadOnlyList<Thing> benches = BoundBenches;
                for (int i = 0; i < benches.Count; i++)
                {
                    GenDraw.DrawLineBetween(parent.DrawPos, benches[i].DrawPos, SimpleColor.Cyan);
                }
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("收料仓连线 Comp_FeedContainer", parent, ex);
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_FeedFilter_Gizmo".Translate(),
                defaultDesc = "DMSNF_FeedFilter_GizmoDesc".Translate(allowedItems.Count),
                icon = TexCommand.SelectShelf,
                action = () => Find.WindowStack.Add(new Dialog_FeedFilter(this))
            };

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_FeedContainer_Bind".Translate(),
                defaultDesc = "DMSNF_FeedContainer_BindDesc".Translate(Props.bindRadius.ToString("0")),
                icon = TexCommand.Install,
                action = OpenBindMenu
            };

            if (BoundBenches.Count > 0)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_FeedContainer_Unbind".Translate(),
                    defaultDesc = "DMSNF_FeedContainer_UnbindDesc".Translate(),
                    icon = TexCommand.ClearPrioritizedWork,
                    action = () =>
                    {
                        if (BoundBenches.Count == 1)
                        {
                            UnbindFrom(BoundBench);
                        }
                        else
                        {
                            OpenUnbindMenu();
                        }
                    }
                };
            }
        }

        public override string CompInspectStringExtra()
        {
            List<string> benchLabels = new List<string>();
            IReadOnlyList<Thing> benches = BoundBenches;
            for (int i = 0; i < benches.Count; i++)
            {
                benchLabels.Add(benches[i].LabelCap.ToString());
            }

            string bench = benchLabels.Count > 0
                ? string.Join(", ", benchLabels)
                : "DMSNF_FeedContainer_None".Translate().ToString();
            string baseText = "DMSNF_FeedContainer_Inspect".Translate(bench, TotalStored, Props.capacity).ToString();
            return baseText + "\n" + "DMSNF_FeedContainer_PriorityInspect".Translate(unloadPriority).ToString();
        }

        /// <summary>
        /// 绑定/解绑工作台。绑定关系记在本仓上（随存档保存）；
        /// 取用方（干活地板的 CompRailWorker）通过 <see cref="FindAllFor"/> 反查。
        /// 同时维护地图组件里的“工作台 → 收料仓列表”反查表，让反查稳定在 O(1)。
        /// </summary>
        public void BindTo(Thing? bench)
        {
            if (bench == null)
            {
                UnbindAll();
                return;
            }

            PruneBoundBenches();
            if (boundBenches.Contains(bench))
            {
                return;
            }

            boundBenches.Add(bench);
            parent.Map?.GetComponent<MapComponent_RailCommands>()?.RegisterContainer(bench, this);
        }

        public void UnbindFrom(Thing? bench)
        {
            if (bench == null)
            {
                return;
            }

            if (boundBenches.Remove(bench))
            {
                parent.Map?.GetComponent<MapComponent_RailCommands>()?.UnregisterContainer(bench, this);
            }
        }

        public void UnbindAll()
        {
            UnbindAll(parent.Map);
        }

        private void UnbindAll(Map? map)
        {
            MapComponent_RailCommands? railComp = map?.GetComponent<MapComponent_RailCommands>();
            for (int i = 0; i < boundBenches.Count; i++)
            {
                railComp?.UnregisterContainer(boundBenches[i], this);
            }

            boundBenches.Clear();
        }

        /// <summary>
        /// 找出绑定到这台工作台的所有收料仓。优先查地图组件里的反查表（O(1)）；
        /// 表里没有（刚造出来还没登记、刚读档、或注册漏了）就扫一遍建筑并把结果记进表里——自愈。
        /// </summary>
        public static List<CompFeedContainer> FindAllFor(Thing? bench)
        {
            List<CompFeedContainer> result = new List<CompFeedContainer>();
            Map? map = bench?.Map;
            if (map == null)
            {
                return result;
            }

            MapComponent_RailCommands? railComp = map.GetComponent<MapComponent_RailCommands>();
            List<CompFeedContainer> cached = railComp?.ContainersFor(bench) ?? new List<CompFeedContainer>();
            if (cached.Count > 0)
            {
                return cached;
            }

            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                CompFeedContainer? container = (buildings[i] as ThingWithComps)?.GetComp<CompFeedContainer>();
                if (container != null && container.IsBoundTo(bench) && !result.Contains(container))
                {
                    railComp?.RegisterContainer(bench, container);
                    result.Add(container);
                }
            }

            return result;
        }

        public static CompFeedContainer? FindFor(Thing? bench)
        {
            List<CompFeedContainer> all = FindAllFor(bench);
            return all.Count > 0 ? all[0] : null;
        }

        private void OpenBindMenu()
        {
            Map map = parent.Map;
            if (map == null)
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                // 绑定标准：玩家自己建好的工作台（IBillGiver，即带清单界面的建筑），
                // 且与本仓的距离在 bindRadius 格内——距离按台子占地的最近一格算。
                if (!(building is IBillGiver) || IsBoundTo(building))
                {
                    continue;
                }

                IntVec3 closestCell = GenAdj.OccupiedRect(building).ClosestCellTo(parent.Position);
                if (!closestCell.InHorDistOf(parent.Position, Props.bindRadius))
                {
                    continue;
                }

                Thing target = building;
                string label = building.LabelCap + "  (" + closestCell.DistanceTo(parent.Position).ToString("0.0") + ")";
                options.Add(new FloatMenuOption(label, () => BindTo(target)));
            }

            if (options.Count == 0)
            {
                Messages.Message("DMSNF_FeedContainer_NoBench".Translate(Props.bindRadius.ToString("0")), parent, MessageTypeDefOf.RejectInput, false);
                return;
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void OpenUnbindMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            IReadOnlyList<Thing> benches = BoundBenches;
            for (int i = 0; i < benches.Count; i++)
            {
                Thing bench = benches[i];
                options.Add(new FloatMenuOption(
                    "DMSNF_FeedContainer_UnbindOne".Translate(bench.LabelCap).ToString(),
                    () => UnbindFrom(bench)));
            }

            if (options.Count > 1)
            {
                options.Add(new FloatMenuOption("DMSNF_FeedContainer_UnbindAll".Translate().ToString(), UnbindAll));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    /// <summary>
    /// 收料仓的进料过滤设置：白名单（物品种类 + 该种类库存上限），可以加多条。
    /// 空列表 = 不过滤（收下所有东西），所以旧存档里的仓行为不变。
    /// 候选物品优先取"绑定工作台当前清单里用得到的种类"，没绑台子时退回全部可搬运物品。
    ///
    /// 布局是"标题 / 提示 / 表头 / 列表 / 底栏"五段。表头与数据行**共用** <see cref="RowColumns"/>
    /// 算列位置——旧版是每处手写偏移量，所以根本没法给列表加表头。
    /// 外观走 <see cref="ColonialOfficeUIUtility"/>（仓库唯一规范色板，见 Docs/ColonialOffice.md §2.5.2）。
    /// </summary>
    public class Dialog_FeedFilter : Window
    {
        private const float DialogWidth = 620f;
        private const float Pad = 12f;
        private const float RowHeight = 30f;
        private const float RowGap = 2f;
        private const float FieldHeight = 24f;
        private const float StoredColumnWidth = 96f;
        private const float CapColumnWidth = 94f;
        private const float RemoveButtonWidth = 72f;
        private const float ColumnGap = 8f;
        private const float ButtonHeight = 28f;
        private const float AddButtonWidth = 160f;
        private const float ClearButtonWidth = 140f;
        private const float CloseButtonWidth = 140f;

        /// <summary>
        /// 滚动条占掉的宽度。**表头与数据行都要减掉它**——两边减不减得一致，
        /// 决定了表头能不能和数据行对齐（表头不在滚动视图里，很容易漏掉这一项）。
        /// </summary>
        private const float ScrollbarWidth = 20f;

        /// <summary>列表区的固定高度：条目多了就滚动，所以窗口高度不随条目数变。</summary>
        private const float ListHeight = 380f;
        private const float PriorityRowHeight = 30f;

        /// <summary>提示段最多占几行——与 <c>ColonialOfficeUIUtility.MissionBriefDescMaxLines</c> 对齐。</summary>
        private const float HintMaxLines = 3f;

        /// <summary>提示段与表头之间的间距（绘制与测量共用）。</summary>
        private const float HintGap = 10f;

        /// <summary>底栏与列表之间的间距（绘制与测量共用）。</summary>
        private const float FooterGap = 10f;

        /// <summary>
        /// "删除"与"清空过滤"用的危险色：常态压暗一档、悬停回到本色——
        /// 与色板里军绿/暖铜那几对的"悬停变亮"习惯一致（色板没有 SpecDangerHover，
        /// 就按 utility 自己的做法从既有常量派生）。
        /// </summary>
        private static readonly Color DangerNormal =
            Color.Lerp(ColonialOfficeUIUtility.SpecDanger, ColonialOfficeUIUtility.SpecNearBlack, 0.25f);

        private static readonly Color DangerHover = ColonialOfficeUIUtility.SpecDanger;

        private readonly CompFeedContainer container;
        private readonly Dictionary<ThingDef, string> buffers = new Dictionary<ThingDef, string>();
        private Vector2 scrollPosition;

        private readonly struct DisplayRow
        {
            public readonly ThingDef Def;
            public readonly ThingDefCountClass? Entry;

            public DisplayRow(ThingDef def, ThingDefCountClass? entry)
            {
                Def = def;
                Entry = entry;
            }
        }

        public Dialog_FeedFilter(CompFeedContainer container)
        {
            this.container = container;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        /// <summary>
        /// 高度由五段内容算出来（列表是定高的，不随条目数变）。只用 <see cref="Text.LineHeightOf"/>——
        /// 纯查表，不依赖 GUI 上下文。**每一项都要与 <see cref="DoWindowContents"/> 的推进量逐条对应。**
        /// </summary>
        public override Vector2 InitialSize => new Vector2(DialogWidth, MeasureContentHeight() + (2f * Pad) + (2f * Margin));

        private float MeasureContentHeight()
        {
            float height = Text.LineHeightOf(GameFont.Medium) + 8f;                     // 标题
            height += (HintMaxLines * Text.LineHeightOf(GameFont.Tiny)) + HintGap;      // 提示（上限 3 行）
            height += Text.LineHeightOf(GameFont.Tiny) + 6f;                            // 表头
            height += ListHeight;                                                       // 列表
            height += 6f + PriorityRowHeight + FooterGap;                               // 优先级
            height += ButtonHeight;                                                     // 底栏
            return height;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont savedFont = Text.Font;
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_FeedFilter_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + 8f;

            ColonialOfficeUIUtility.DrawBriefDescription(
                inner, ref y, "DMSNF_FeedFilter_Hint".Translate(), GameFont.Tiny, HintGap);

            // 表头宽度与数据行一致（都扣掉滚动条），否则列会错位
            DrawHeaderRow(new Rect(inner.x, y, inner.width - ScrollbarWidth, Text.LineHeightOf(GameFont.Tiny)));
            y += Text.LineHeightOf(GameFont.Tiny) + 6f;

            DrawList(new Rect(inner.x, y, inner.width, ListHeight));
            y += ListHeight + 6f;

            DrawPriorityRow(new Rect(inner.x, y, inner.width, PriorityRowHeight));
            y += PriorityRowHeight + FooterGap;

            DrawFooter(inner, y);
            Text.Font = savedFont;
        }

        /// <summary>表头三列：物品 / 已存 / 上限（删除列没有标题）。列位置与数据行同一套算法。</summary>
        private static void DrawHeaderRow(Rect row)
        {
            RowColumns(row, out Rect name, out Rect stored, out Rect cap, out Rect _);
            Color color = ColonialOfficeUIUtility.SpecTextMutedBlue;
            ColonialOfficeUIUtility.DrawColoredLabel(name, "DMSNF_FeedFilter_ColItem".Translate(), color, GameFont.Tiny, TextAnchor.MiddleLeft);
            ColonialOfficeUIUtility.DrawColoredLabel(stored, "DMSNF_FeedFilter_ColStored".Translate(), color, GameFont.Tiny, TextAnchor.MiddleLeft);
            ColonialOfficeUIUtility.DrawColoredLabel(cap, "DMSNF_FeedFilter_ColCap".Translate(), color, GameFont.Tiny, TextAnchor.MiddleLeft);

            // 表头下面一条细分隔线，把表头和数据分开
            Widgets.DrawBoxSolid(new Rect(row.x, row.yMax, row.width, 1f), DividerColor);
        }

        private List<DisplayRow> BuildDisplayRows()
        {
            List<DisplayRow> rows = new List<DisplayRow>();
            HashSet<ThingDef> seen = new HashSet<ThingDef>();

            // 倒着加：新加的白名单种类在最上面（与旧版顺序习惯一致）。
            for (int i = container.allowedItems.Count - 1; i >= 0; i--)
            {
                ThingDefCountClass entry = container.allowedItems[i];
                if (entry?.thingDef == null || !seen.Add(entry.thingDef))
                {
                    continue;
                }

                rows.Add(new DisplayRow(entry.thingDef, entry));
            }

            // 仓里已经有的东西也要列出来，否则“已存料”和每行的“现有”对不上。
            ThingOwner contents = container.GetDirectlyHeldThings();
            for (int i = 0; i < contents.Count; i++)
            {
                ThingDef? def = contents[i]?.def;
                if (def == null || !seen.Add(def))
                {
                    continue;
                }

                rows.Add(new DisplayRow(def, null));
            }

            return rows;
        }

        private void DrawList(Rect listRect)
        {
            List<DisplayRow> rows = BuildDisplayRows();
            if (rows.Count == 0)
            {
                ColonialOfficeUIUtility.DrawChannelEmptyState(listRect, "DMSNF_FeedFilter_Empty".Translate());
                return;
            }

            Rect viewRect = new Rect(0f, 0f, listRect.width - ScrollbarWidth, Mathf.Max(listRect.height, (rows.Count * (RowHeight + RowGap)) + 8f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            float y = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                DisplayRow displayRow = rows[i];
                Rect row = new Rect(0f, y, viewRect.width, RowHeight);
                RowColumns(row, out Rect name, out Rect stored, out Rect cap, out Rect remove);

                ColonialOfficeUIUtility.DrawColoredLabel(name, displayRow.Def.LabelCap, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);
                ColonialOfficeUIUtility.DrawColoredLabel(stored,
                    "DMSNF_FeedFilter_Stored".Translate(container.StoredOf(displayRow.Def)),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Tiny,
                    TextAnchor.MiddleLeft);

                ThingDefCountClass? entry = displayRow.Entry;
                if (entry != null)
                {
                    // 上限仍是原版输入框：量程 1-100000，± 步进反而难用（这一套暗色界面也还没有样式化输入框）
                    string buffer = BufferFor(entry);
                    int count = entry.count;
                    Widgets.TextFieldNumeric(cap, ref count, ref buffer, 1, 100000);
                    entry.count = count;
                    buffers[entry.thingDef] = buffer;

                    if (ColonialOfficeUIUtility.DrawTintedActionButton(remove, "DMSNF_FeedFilter_Remove".Translate(), true, DangerNormal, DangerHover))
                    {
                        container.allowedItems.Remove(entry);
                        buffers.Remove(entry.thingDef);
                    }
                }
                else
                {
                    string capText = container.allowedItems.Count == 0
                        ? "DMSNF_FeedFilter_Unlimited".Translate().ToString()
                        : "DMSNF_FeedFilter_NotInList".Translate().ToString();
                    ColonialOfficeUIUtility.DrawColoredLabel(cap, capText, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
                }

                Widgets.DrawBoxSolid(new Rect(row.x, row.yMax, row.width, 1f), DividerColor);
                y += RowHeight + RowGap;
            }

            Widgets.EndScrollView();
        }

        private void DrawPriorityRow(Rect row)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(row.x, row.y, 200f, row.height),
                "DMSNF_FeedFilter_Priority".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            int step = RailStepUtility.DeltaFromModifiers();
            Rect minusRect = new Rect(row.x + 200f, row.y + ((row.height - 24f) * 0.5f), 24f, 24f);
            Rect valueRect = new Rect(minusRect.xMax + 6f, row.y, 80f, row.height);
            Rect plusRect = new Rect(valueRect.xMax + 6f, minusRect.y, 24f, 24f);

            if (ColonialOfficeUIUtility.DrawSmallStepButton(minusRect, "−", true))
            {
                container.unloadPriority = Mathf.Clamp(container.unloadPriority - step, -999, 999);
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                valueRect,
                container.unloadPriority.ToString(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleCenter);

            if (ColonialOfficeUIUtility.DrawSmallStepButton(plusRect, "+", true))
            {
                container.unloadPriority = Mathf.Clamp(container.unloadPriority + step, -999, 999);
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(plusRect.xMax + 10f, row.y, row.width - (plusRect.xMax - row.x) - 10f, row.height),
                "DMSNF_FeedFilter_PriorityHint".Translate(),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
        }

        private void DrawFooter(Rect inner, float y)
        {
            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.x, y, AddButtonWidth, ButtonHeight),
                "DMSNF_FeedFilter_Add".Translate(),
                enabled: true))
            {
                OpenAddMenu();
            }

            // 清空用危险色，跟旁边两个普通操作区分开——它是一下清掉整张白名单
            if (ColonialOfficeUIUtility.DrawTintedActionButton(
                new Rect(inner.x + AddButtonWidth + ColumnGap, y, ClearButtonWidth, ButtonHeight),
                "DMSNF_FeedFilter_Clear".Translate(),
                true,
                DangerNormal,
                DangerHover))
            {
                container.allowedItems.Clear();
                buffers.Clear();
            }

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.xMax - CloseButtonWidth, y, CloseButtonWidth, ButtonHeight),
                "DMSNF_FeedFilter_Close".Translate(),
                enabled: true))
            {
                Close();
            }
        }

        /// <summary>行内细分隔线：SpecDivider 低透明度，随列表滚动。</summary>
        private static Color DividerColor => new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.35f);

        /// <summary>
        /// 一行的四列几何（物品名 / 已存 / 上限 / 删除）。**表头与数据行共用这一处**，
        /// 不要再在调用点手写偏移量——两处各写一套的话，表头和数据行一定会错位。
        /// 名与已存列占整行高（文字垂直居中），上限与删除是缩在行内的控件。
        /// </summary>
        private static void RowColumns(Rect row, out Rect name, out Rect stored, out Rect cap, out Rect remove)
        {
            float fieldTop = row.y + ((row.height - FieldHeight) * 0.5f);
            float nameWidth = row.width - StoredColumnWidth - CapColumnWidth - RemoveButtonWidth - (3f * ColumnGap);
            name = new Rect(row.x, row.y, nameWidth, row.height);
            stored = new Rect(name.xMax + ColumnGap, row.y, StoredColumnWidth, row.height);
            cap = new Rect(stored.xMax + ColumnGap, fieldTop, CapColumnWidth, FieldHeight);
            remove = new Rect(cap.xMax + ColumnGap, fieldTop, RemoveButtonWidth, FieldHeight);
        }

        private string BufferFor(ThingDefCountClass entry)
        {
            if (!buffers.TryGetValue(entry.thingDef, out string? buffer) || buffer.NullOrEmpty())
            {
                buffer = entry.count.ToString();
                buffers[entry.thingDef] = buffer;
            }

            return buffer;
        }

        private void OpenAddMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (ThingDef def in CandidateDefs())
            {
                if (container.EntryFor(def) != null)
                {
                    continue;
                }

                ThingDef captured = def;
                options.Add(new FloatMenuOption(def.LabelCap, () => AddEntry(captured)));
            }

            if (options.Count == 0)
            {
                Messages.Message("DMSNF_FeedFilter_NoCandidates".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            options.Sort((a, b) => string.CompareOrdinal(a.Label, b.Label));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AddEntry(ThingDef def)
        {
            if (container.EntryFor(def) != null)
            {
                return;
            }

            // 默认上限给一叠的量，玩家再按需改
            container.allowedItems.Add(new ThingDefCountClass(def, Mathf.Max(1, def.stackLimit)));
        }

        /// <summary>
        /// 候选物品：绑定工作台当前清单里用得到的种类；没绑台子或清单里没有配料时，
        /// 退回"所有可搬运物品"（列表会长一点，但保证能选到东西）。
        /// </summary>
        private IEnumerable<ThingDef> CandidateDefs()
        {
            HashSet<ThingDef> result = new HashSet<ThingDef>();
            IReadOnlyList<Thing> benches = container.BoundBenches;
            for (int b = 0; b < benches.Count; b++)
            {
                if (!(benches[b] is IBillGiver giver) || giver.BillStack == null)
                {
                    continue;
                }

                List<Bill> bills = giver.BillStack.Bills;
                for (int i = 0; i < bills.Count; i++)
                {
                    RecipeDef? recipe = bills[i].recipe;
                    if (recipe?.ingredients == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < recipe.ingredients.Count; j++)
                    {
                        foreach (ThingDef def in recipe.ingredients[j].filter.AllowedThingDefs)
                        {
                            result.Add(def);
                        }
                    }
                }
            }

            if (result.Count == 0)
            {
                List<ThingDef> all = DefDatabase<ThingDef>.AllDefsListForReading;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].category == ThingCategory.Item && all[i].EverHaulable)
                    {
                        result.Add(all[i]);
                    }
                }
            }

            return result;
        }
    }
}
