// =============================================================
// 轨道指令模型
// =============================================================
/// <summary>
/// 轨道指令模型（纯逻辑，不进游戏 API）：
/// 朝向枚举、单格指令字节的打包、道岔三出口（附加层的分支部分）、判据→出口的映射。
/// 这个文件不引用 Verse/Unity，单元测试工程直接链接它。
/// </summary>

namespace DMSNF
{
    /// <summary>
    /// 轨道朝向。枚举在 XML 里按成员名解析：&lt;direction&gt;North&lt;/direction&gt;。
    /// 数值顺序与 Rot4.AsInt 一致（北 0 / 东 1 / 南 2 / 西 3），所以建筑旋转可以直接转成朝向。
    /// 本文件保持"纯枚举"（不引用 Verse），单元测试工程会直接链接它。
    /// </summary>
    public enum RailDirection
    {
        North,
        East,
        South,
        West
    }

    /// <summary>轨道建筑的种类，决定它往地图指令网格里写什么指令。</summary>
    public enum RailCommandKind : byte
    {
        /// <summary>方向轨道：按建筑自身的旋转方向推进。</summary>
        DirectionalRail = 0,

        /// <summary>装货站：沿用上一格方向；手空时把周围散落物捡起来。</summary>
        LoadStation = 1,

        /// <summary>卸货站：沿用上一格方向；把携带物卸进相邻工作台的收料仓。</summary>
        UnloadStation = 2,

        /// <summary>干活地板：沿用上一格方向；看相邻工作台有没有活，有就干。</summary>
        WorkTile = 3,

        /// <summary>道岔：出口方向存在附加层里（三个出口对应判据输出 0/1/2），本身默认直行。</summary>
        Branch = 4,

        /// <summary>充电节点：沿用上一格方向；电量没满就停下补电，充满继续走。</summary>
        ChargeStation = 5
    }

    /// <summary>
    /// 单格的轨道指令，打包成一个 byte 存进 <see cref="MapComponent_RailCommands"/>：
    /// bit0-1 方向、bit2 沿用上一格方向、bit3 装货、bit4 卸货、bit5 干活、bit6 附加层、bit7 有效位。
    ///
    /// 这 8 位已经排满了，所以"这一格是哪种特殊节点、要不要额外参数"一律走附加层
    /// （<see cref="RailAuxNode"/>，一格一个 int 的稀疏层）：道岔的三个出口方向、充电节点的种类标志都在那儿。
    /// 机械体先读本层拿到标志，只有标志为真时才去读附加层。
    /// </summary>
    public struct RailCommand
    {
        private const byte DirectionMask = 0b0000_0011;
        private const byte InheritFlag = 0b0000_0100;
        private const byte LoadFlag = 0b0000_1000;
        private const byte UnloadFlag = 0b0001_0000;
        private const byte WorkFlag = 0b0010_0000;
        private const byte AuxFlag = 0b0100_0000;
        private const byte PresentFlag = 0b1000_0000;

        public RailDirection direction;
        public bool inheritDirection;
        public bool load;
        public bool unload;
        public bool work;
        public bool aux;

        public byte Pack()
        {
            byte raw = PresentFlag;
            raw |= (byte)((byte)direction & DirectionMask);
            if (inheritDirection)
            {
                raw |= InheritFlag;
            }

            if (load)
            {
                raw |= LoadFlag;
            }

            if (unload)
            {
                raw |= UnloadFlag;
            }

            if (work)
            {
                raw |= WorkFlag;
            }

            if (aux)
            {
                raw |= AuxFlag;
            }

            return raw;
        }

        public static bool TryUnpack(byte raw, out RailCommand command)
        {
            command = default;
            if ((raw & PresentFlag) == 0)
            {
                return false;
            }

            command.direction = (RailDirection)(raw & DirectionMask);
            command.inheritDirection = (raw & InheritFlag) != 0;
            command.load = (raw & LoadFlag) != 0;
            command.unload = (raw & UnloadFlag) != 0;
            command.work = (raw & WorkFlag) != 0;
            command.aux = (raw & AuxFlag) != 0;
            return true;
        }

        /// <summary>按建筑种类和它的朝向算出该格指令。</summary>
        public static RailCommand ForKind(RailCommandKind kind, RailDirection rotationDirection)
        {
            switch (kind)
            {
                case RailCommandKind.LoadStation:
                    return new RailCommand { direction = rotationDirection, inheritDirection = true, load = true };
                case RailCommandKind.UnloadStation:
                    return new RailCommand { direction = rotationDirection, inheritDirection = true, unload = true };
                case RailCommandKind.WorkTile:
                    return new RailCommand { direction = rotationDirection, inheritDirection = true, work = true };
                case RailCommandKind.Branch:
                    // 道岔默认直行；出口由附加层决定，判据不成立/出口留空时就走这条直行路径
                    return new RailCommand { direction = rotationDirection, inheritDirection = true, aux = true };
                case RailCommandKind.ChargeStation:
                    // 充电节点本身不定义方向：沿用进入方向，停下还是继续由电量决定
                    return new RailCommand { direction = rotationDirection, inheritDirection = true, aux = true };
                default:
                    return new RailCommand { direction = rotationDirection };
            }
        }
    }

    /// <summary>
    /// 道岔的三个出口，打包成一个 int 存进 <see cref="MapComponent_RailCommands"/> 的分岔层：
    /// 每个出口占 3 bit，**0 = 留空、1-4 = 北/东/南/西**，三个出口分别对应判据输出的 0 / 1 / 2。
    ///
    /// 编码特意让"留空"是 0：稀疏存盘与"这格没有分岔数据"都以 0 为空，
    /// 三出口全空时整格就是 0（<see cref="Packed"/> 也是 0），不会在存档里留下无用记录。
    ///
    /// **留空表示"没有这条支线"**：机械体走到这个节点上、判据又输出到这一路时，
    /// 就按进入方向直行通过（见 <see cref="TryResolve"/>），不会被卡在节点上。
    ///
    /// 本文件是纯逻辑（只用 <see cref="RailDirection"/> 枚举），单元测试工程会直接链接它。
    /// </summary>
    public struct RailBranch
    {
        /// <summary>出口数量，对应判据输出 0 / 1 / 2。</summary>
        public const int SlotCount = 3;

        private const int BitsPerSlot = 3;
        private const int SlotMask = (1 << BitsPerSlot) - 1;

        private int packed;

        public static RailBranch FromPacked(int packed)
        {
            RailBranch branch = default;
            branch.packed = packed;
            return branch;
        }

        public int Packed => packed;

        /// <summary>三个出口是否都留空（此时这个节点等价于一段普通轨道）。</summary>
        public bool IsEmpty
        {
            get
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (Slot(i) != null)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>第 index 个出口的方向；留空（或数据越界）返回 null。</summary>
        public RailDirection? Slot(int index)
        {
            if (index < 0 || index >= SlotCount)
            {
                return null;
            }

            int value = (packed >> (index * BitsPerSlot)) & SlotMask;
            return value >= 1 && value <= 4 ? (RailDirection)(value - 1) : (RailDirection?)null;
        }

        /// <summary>设置第 index 个出口的方向；传 null 表示留空。越界的 index 会被忽略。</summary>
        public void SetSlot(int index, RailDirection? direction)
        {
            if (index < 0 || index >= SlotCount)
            {
                return;
            }

            int value = direction.HasValue ? (int)direction.Value + 1 : 0;
            int shift = index * BitsPerSlot;
            packed = (packed & ~(SlotMask << shift)) | ((value & SlotMask) << shift);
        }

        /// <summary>
        /// 取第 index 个出口的方向。出口留空时退回"进入方向"（直行）——前提是机械体有进入方向；
        /// 没有（例如被开发者模式直接放在节点上）则返回 false，调用方保持不动。
        /// </summary>
        public bool TryResolve(int index, bool hasIncoming, RailDirection incoming, out RailDirection direction)
        {
            direction = incoming;

            RailDirection? slot = Slot(index);
            if (slot.HasValue)
            {
                direction = slot.Value;
                return true;
            }

            return hasIncoming;
        }
    }

    /// <summary>附加层一格的节点种类。</summary>
    public enum RailAuxKind : byte
    {
        /// <summary>没有附加数据（等价于一段普通轨道）。</summary>
        None = 0,

        /// <summary>道岔：三个出口按判据输出选一个。</summary>
        Branch = 1,

        /// <summary>充电节点：机械体没充满就停下补电。</summary>
        Charge = 2
    }

    /// <summary>
    /// 地图指令网格"附加层"里的一格：节点种类 + 道岔的三个出口，一起打包成一个 int。
    /// 位序：bit0-8 = 三个出口（沿用 <see cref="RailBranch"/> 的编码），bit9-10 = 节点种类。
    ///
    /// 为什么单开一层：主层那个字节已经排满（方向 / 沿用方向 / 装货 / 卸货 / 干活 / 附加层标志 / 有效位），
    /// 道岔要三个方向、充电节点要一个种类标志，都塞不进去。
    /// 主层的"附加层标志"告诉机械体这一格要不要来读这里。
    ///
    /// 种类为 None 且出口全空时整格打包成 0，与稀疏存盘的"这格没有数据"一致。
    /// 纯逻辑（只用枚举与 <see cref="RailBranch"/>），单元测试工程会直接链接它。
    /// </summary>
    public struct RailAuxNode
    {
        private const int KindShift = 9;
        private const int KindMask = 0b11;
        private const int BranchMask = (1 << KindShift) - 1;

        private RailBranch branch;
        private RailAuxKind kind;

        public static RailAuxNode FromPacked(int packed)
        {
            RailAuxNode node = default;
            node.branch = RailBranch.FromPacked(packed & BranchMask);
            node.kind = (RailAuxKind)((packed >> KindShift) & KindMask);
            return node;
        }

        /// <summary>
        /// 打包。出口部分先按 <see cref="BranchMask"/> 截断再加种类位：
        /// 把整段 int 直接或上去的话，旧种类位会和新种类位"或"出第三种取值。
        /// </summary>
        public int Packed => (branch.Packed & BranchMask) | (((int)kind & KindMask) << KindShift);

        public RailAuxKind Kind
        {
            get => kind;
            set => kind = value;
        }

        public RailBranch Branch
        {
            get => branch;
            set => branch = value;
        }

        /// <summary>这一格什么都没记（普通轨道）。注意：只要是充电节点，就算出口全空也不算空。</summary>
        public bool IsEmpty => kind == RailAuxKind.None && branch.IsEmpty;

        public RailDirection? Slot(int index)
        {
            return branch.Slot(index);
        }

        public void SetSlot(int index, RailDirection? direction)
        {
            branch.SetSlot(index, direction);
        }

        /// <summary>取第 index 个出口的方向，留空时沿用进入方向。见 <see cref="RailBranch.TryResolve"/>。</summary>
        public bool TryResolve(int index, bool hasIncoming, RailDirection incoming, out RailDirection direction)
        {
            return branch.TryResolve(index, hasIncoming, incoming, out direction);
        }
    }

    /// <summary>
    /// 道岔判据到"出口号"的映射。三个出口固定对应输出 0 / 1 / 2，判据不同、含义不同：
    /// 数值判据（电量、编号）——更低 → 0、相等 → 1、更高 → 2；
    /// 清单判据（手中货物）——清单内 → 0、清单外 → 1、空手 → 2。
    /// 纯函数，单元测试工程会直接链接它。
    /// </summary>
    public static class RailSwitchMath
    {
        /// <summary>数值判据：更低 → 0、相等 → 1、更高 → 2。</summary>
        public static int CompareOutput(float value, float threshold)
        {
            if (value < threshold)
            {
                return 0;
            }

            return value > threshold ? 2 : 1;
        }

        /// <summary>清单判据：清单内 → 0、清单外 → 1、空手 → 2。</summary>
        public static int ItemOutput(bool carrying, bool matches)
        {
            if (!carrying)
            {
                return 2;
            }

            return matches ? 0 : 1;
        }
    }
}
