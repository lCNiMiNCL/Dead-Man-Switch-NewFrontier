using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 全地图的轨道指令网格。
    ///
    /// 运行期：`byte[]` 按 `map.cellIndices` 索引，读一格就是一次数组索引（O(1)、无哈希）。
    /// 存盘：稀疏化成两张并行的 int 表（只记非空格子），所以存档只增加几十字节~几 KB。
    /// 读档：组件数据在 `Map.ExposeData` 里就位，而轨道建筑是在之后的 `Map.FinalizeLoading()`
    /// 才 spawn 的——所以"机械体第一次读"时网格一定已经完整，不存在加载时序窗口。
    ///
    /// 数据来源：轨道建筑（生成时写、销毁时擦）+ 一次"对照地图校验"（把旧版地形轨道也收进来、
    /// 清掉没有任何轨道来源的孤儿格子）。
    ///
    /// **两层结构**：主层是"一格一个指令字节"（方向/装货/卸货/干活/附加层标志）；
    /// 附加层（<see cref="RailAuxNode"/>）另存一格一个 int——道岔的三个出口是 6 位、充电节点的种类还要 2 位，
    /// 主层那个字节已经排满，塞不下。两层用同一套稀疏存盘与同样的"对照地图校验"清理，
    /// 读附加层前先看主层的附加层标志。
    /// </summary>
    public class MapComponent_RailCommands : MapComponent
    {
        private byte[]? grid;

        private List<int> packedCells = new List<int>();
        private List<int> packedValues = new List<int>();
        private bool packedPending;
        private bool validated;

        private int[]? auxGrid;
        private List<int> packedAuxCells = new List<int>();
        private List<int> packedAuxValues = new List<int>();
        private bool packedAuxPending;

        // "工作台 → 收料仓列表"反查表：机械体派单时要频繁问"这台台子绑了哪些仓"，
        // 以前每次都要扫一遍全部殖民者建筑（O(建筑数) × GetComp）。这张表由收料仓自己在
        // 生成/绑定/解绑/销毁时维护，查表就是 O(1)。
        // 表是派生数据，不存盘：读档后靠收料仓 PostSpawnSetup 重新登记（见 Comp_FeedContainer）。
        private readonly Dictionary<Thing, List<CompFeedContainer>> benchContainers =
            new Dictionary<Thing, List<CompFeedContainer>>();

        public void RegisterContainer(Thing? bench, CompFeedContainer? container)
        {
            if (bench == null || container == null)
            {
                return;
            }

            if (!benchContainers.TryGetValue(bench, out List<CompFeedContainer>? list))
            {
                list = new List<CompFeedContainer>();
                benchContainers[bench] = list;
            }

            if (!list.Contains(container))
            {
                list.Add(container);
            }
        }

        public void UnregisterContainer(Thing? bench, CompFeedContainer? container)
        {
            if (bench == null || container == null)
            {
                return;
            }

            if (!benchContainers.TryGetValue(bench, out List<CompFeedContainer>? list))
            {
                return;
            }

            list.Remove(container);
            if (list.Count == 0)
            {
                benchContainers.Remove(bench);
            }
        }

        /// <summary>查这台台子绑定的所有收料仓；顺带把已经失效的登记清掉。</summary>
        public List<CompFeedContainer> ContainersFor(Thing? bench)
        {
            List<CompFeedContainer> result = new List<CompFeedContainer>();
            if (bench == null || !benchContainers.TryGetValue(bench, out List<CompFeedContainer>? list))
            {
                return result;
            }

            for (int i = list.Count - 1; i >= 0; i--)
            {
                CompFeedContainer? container = list[i];
                if (container == null || container.parent == null || container.parent.Destroyed
                    || !container.parent.Spawned || !container.IsBoundTo(bench))
                {
                    list.RemoveAt(i);
                    continue;
                }

                result.Add(container);
            }

            if (list.Count == 0)
            {
                benchContainers.Remove(bench);
            }

            return result;
        }

        public MapComponent_RailCommands(Map map) : base(map)
        {
        }

        public bool TryGet(IntVec3 cell, out RailCommand command)
        {
            command = default;
            if (!cell.InBounds(map))
            {
                return false;
            }

            byte raw = EnsureGrid()[map.cellIndices.CellToIndex(cell)];
            return RailCommand.TryUnpack(raw, out command);
        }

        public void Set(IntVec3 cell, byte raw)
        {
            if (cell.InBounds(map))
            {
                EnsureGrid()[map.cellIndices.CellToIndex(cell)] = raw;
            }
        }

        public void Clear(IntVec3 cell)
        {
            Set(cell, 0);
        }

        public void SetRect(CellRect rect, byte raw)
        {
            foreach (IntVec3 cell in rect)
            {
                Set(cell, raw);
            }
        }

        public void ClearRect(CellRect rect)
        {
            foreach (IntVec3 cell in rect)
            {
                Clear(cell);
            }
        }

        /// <summary>读一格的附加层数据；格子没有附加数据时返回 false（调用方按普通轨道处理）。</summary>
        public bool TryGetAux(IntVec3 cell, out RailAuxNode node)
        {
            node = default;
            if (!cell.InBounds(map))
            {
                return false;
            }

            int packed = EnsureAuxGrid()[map.cellIndices.CellToIndex(cell)];
            if (packed == 0)
            {
                return false;
            }

            node = RailAuxNode.FromPacked(packed);
            return true;
        }

        /// <summary>写一格的附加层数据。整格为空（普通轨道）时直接擦掉，省一次存盘。</summary>
        public void SetAux(IntVec3 cell, RailAuxNode node)
        {
            if (!cell.InBounds(map))
            {
                return;
            }

            EnsureAuxGrid()[map.cellIndices.CellToIndex(cell)] = node.IsEmpty ? 0 : node.Packed;
        }

        public void ClearAux(IntVec3 cell)
        {
            if (cell.InBounds(map))
            {
                EnsureAuxGrid()[map.cellIndices.CellToIndex(cell)] = 0;
            }
        }

        public void ClearAuxRect(CellRect rect)
        {
            foreach (IntVec3 cell in rect)
            {
                ClearAux(cell);
            }
        }

        /// <summary>
        /// 全局轨道方向叠加层：由轨道控制中心的开关控制，默认关闭。
        /// 只绘制当前视野内的格子，每帧一次；运行期仍是数组索引，不做全图扫描。
        /// </summary>
        public override void MapComponentDraw()
        {
            base.MapComponentDraw();
            try
            {
                if (!(DMSNF_Mod.Settings?.railOverlayEnabled ?? false))
                {
                    return;
                }

                CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(2).ClipInsideMap(map);
                foreach (IntVec3 cell in view)
                {
                    if (!TryGet(cell, out RailCommand command))
                    {
                        continue;
                    }

                    if (command.aux && TryGetAux(cell, out RailAuxNode node) && node.Kind == RailAuxKind.Branch)
                    {
                        DrawBranchOverlay(cell, node);
                        continue;
                    }

                    if (command.inheritDirection)
                    {
                        continue;
                    }

                    IntVec3 target = cell + command.direction.ToOffset();
                    if (target.InBounds(map))
                    {
                        GenDraw.DrawLineBetween(
                            cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                            target.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                            SimpleColor.White);
                    }
                }
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("全局轨道叠加层 MapComponent_RailCommands", null, ex);
            }
        }

        private void DrawBranchOverlay(IntVec3 cell, RailAuxNode node)
        {
            for (int i = 0; i < RailBranch.SlotCount; i++)
            {
                RailDirection? direction = node.Slot(i);
                if (!direction.HasValue)
                {
                    continue;
                }

                IntVec3 target = cell + direction.Value.ToOffset();
                if (!target.InBounds(map))
                {
                    continue;
                }

                SimpleColor color = i switch
                {
                    0 => SimpleColor.Yellow,
                    1 => SimpleColor.Cyan,
                    _ => SimpleColor.Magenta
                };

                GenDraw.DrawLineBetween(
                    cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    target.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    color);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();

            if (Scribe.mode == LoadSaveMode.Saving && grid != null)
            {
                PackToSparse();
            }

            if (Scribe.mode == LoadSaveMode.Saving && auxGrid != null)
            {
                PackAuxToSparse();
            }

            Scribe_Collections.Look(ref packedCells, "railCommandCells", LookMode.Value);
            Scribe_Collections.Look(ref packedValues, "railCommandValues", LookMode.Value);
            Scribe_Collections.Look(ref packedAuxCells, "railAuxCells", LookMode.Value);
            Scribe_Collections.Look(ref packedAuxValues, "railAuxValues", LookMode.Value);

            // 数组不直接存盘：读档后第一次用到时按稀疏表回填（那时 cellIndices 一定已就绪）。
            packedPending = packedCells != null && packedValues != null && packedCells.Count > 0;
            packedAuxPending = packedAuxCells != null && packedAuxValues != null && packedAuxCells.Count > 0;

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                packedCells ??= new List<int>();
                packedValues ??= new List<int>();
                packedAuxCells ??= new List<int>();
                packedAuxValues ??= new List<int>();
            }
        }

        /// <summary>
        /// 对照地图校验一次（地图加载完成时调用）：清掉网格里没有轨道建筑支撑的孤儿格子。
        /// 主层与附加层一起清——道岔/充电节点被拆掉后，附加数据不能留在存盘里变成幽灵节点。
        /// 若发现“地图上明明有轨道建筑，但主层一个指令都没有”，说明组件是迟到注入/旧数据损坏，
        /// 转走 <see cref="RebuildRuntimeCaches"/> 重建，而不是只清孤儿。
        /// 成本：两趟全图扫描（默认图 6.25 万格，亚毫秒级），每张地图一次。
        /// </summary>
        public void ValidateAgainstMap()
        {
            if (validated)
            {
                return;
            }

            validated = true;
            byte[] cells = EnsureGrid();

            HashSet<int> liveCells = new HashSet<int>();
            foreach (ThingDef railDef in RailDefs())
            {
                List<Thing> things = map.listerThings.ThingsOfDef(railDef);
                for (int i = 0; i < things.Count; i++)
                {
                    foreach (IntVec3 cell in GenAdj.OccupiedRect(things[i]))
                    {
                        if (cell.InBounds(map))
                        {
                            liveCells.Add(map.cellIndices.CellToIndex(cell));
                        }
                    }
                }
            }

            // 轨道建筑存在但主层全空：多半是组件在建筑 spawn 之后才注入，PostSpawnSetup 的写入被 null 掉了。
            if (liveCells.Count > 0 && !AnyPackedCell(cells))
            {
                RebuildRuntimeCaches();
                return;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != 0 && !liveCells.Contains(i))
                {
                    cells[i] = 0;
                }
            }

            int[] aux = EnsureAuxGrid();
            for (int i = 0; i < aux.Length; i++)
            {
                if (aux[i] != 0 && !liveCells.Contains(i))
                {
                    aux[i] = 0;
                }
            }
        }

        /// <summary>
        /// 按地图当前 Thing 列表重建主指令层与附加层。
        /// 只在组件迟到注入（老档/组件丢失）或检测到网格与地图不一致时使用；正常读档仍走稀疏表。
        /// </summary>
        public void RebuildRuntimeCaches()
        {
            byte[] cells = EnsureGrid();
            int[] aux = EnsureAuxGrid();
            System.Array.Clear(cells, 0, cells.Length);
            System.Array.Clear(aux, 0, aux.Length);

            benchContainers.Clear();
            packedPending = false;
            packedAuxPending = false;
            validated = true;

            List<Thing> things = map.listerThings.AllThings;
            for (int i = 0; i < things.Count; i++)
            {
                if (!(things[i] is ThingWithComps thing))
                {
                    continue;
                }

                thing.GetComp<CompRailCommandSource>()?.ReapplyToGrid();
                thing.GetComp<CompRailBranch>()?.ReapplyToGrid();
                thing.GetComp<CompRailChargeNode>()?.ReapplyToGrid();

                CompFeedContainer? feed = thing.GetComp<CompFeedContainer>();
                if (feed != null)
                {
                    IReadOnlyList<Thing> benches = feed.BoundBenches;
                    for (int b = 0; b < benches.Count; b++)
                    {
                        RegisterContainer(benches[b], feed);
                    }
                }
            }
        }

        private static bool AnyPackedCell(byte[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != 0)
                {
                    return true;
                }
            }

            return false;
        }

        // 静态缓存假设：只依赖 DefDatabase 在启动/Def 加载后固定的 ThingDef 列表。
        // 当前模组模型不支持运行中注入或移除 ThingDef；如果以后支持，必须在这里清空 railDefs 并重扫。
        private static List<ThingDef>? railDefs;

        /// <summary>挂了 CompRailCommandSource 的建筑 def（轨道/站点建筑）。</summary>
        private static List<ThingDef> RailDefs()
        {
            if (railDefs == null)
            {
                railDefs = new List<ThingDef>();
                foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    if (def.comps == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < def.comps.Count; i++)
                    {
                        if (def.comps[i] is CompProperties_RailCommandSource)
                        {
                            railDefs.Add(def);
                            break;
                        }
                    }
                }
            }

            return railDefs;
        }

        private byte[] EnsureGrid()
        {
            if (grid == null)
            {
                grid = new byte[map.cellIndices.NumGridCells];
                if (packedPending)
                {
                    UnpackFromSparse();
                    packedPending = false;
                }
            }

            return grid;
        }

        private int[] EnsureAuxGrid()
        {
            if (auxGrid == null)
            {
                auxGrid = new int[map.cellIndices.NumGridCells];
                if (packedAuxPending)
                {
                    UnpackAuxFromSparse();
                    packedAuxPending = false;
                }
            }

            return auxGrid;
        }

        private void PackToSparse()
        {
            packedCells.Clear();
            packedValues.Clear();
            byte[] cells = grid!;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != 0)
                {
                    packedCells.Add(i);
                    packedValues.Add(cells[i]);
                }
            }
        }

        private void UnpackFromSparse()
        {
            if (packedCells == null || packedValues == null)
            {
                return;
            }

            int count = Mathf.Min(packedCells.Count, packedValues.Count);
            for (int i = 0; i < count; i++)
            {
                int index = packedCells[i];
                if (index >= 0 && index < grid!.Length)
                {
                    grid[index] = (byte)packedValues[i];
                }
            }

            packedCells.Clear();
            packedValues.Clear();
        }

        private void PackAuxToSparse()
        {
            packedAuxCells.Clear();
            packedAuxValues.Clear();
            int[] aux = auxGrid!;
            for (int i = 0; i < aux.Length; i++)
            {
                if (aux[i] != 0)
                {
                    packedAuxCells.Add(i);
                    packedAuxValues.Add(aux[i]);
                }
            }
        }

        private void UnpackAuxFromSparse()
        {
            if (packedAuxCells == null || packedAuxValues == null)
            {
                return;
            }

            int count = Mathf.Min(packedAuxCells.Count, packedAuxValues.Count);
            for (int i = 0; i < count; i++)
            {
                int index = packedAuxCells[i];
                if (index >= 0 && index < auxGrid!.Length)
                {
                    auxGrid[index] = packedAuxValues[i];
                }
            }

            packedAuxCells.Clear();
            packedAuxValues.Clear();
        }
    }
}
