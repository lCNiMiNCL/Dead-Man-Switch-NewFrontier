namespace DMSNF.Tests;

/// <summary>
/// 道岔出口的打包与判据映射。这两块是"存档格式"和"分流规则"的根，
/// 出错不会立刻报异常、只会让机械体走错路，所以用单测钉住。
/// </summary>
public class RailBranchTests
{
    private static readonly RailDirection?[] Choices =
    {
        null,
        RailDirection.North,
        RailDirection.East,
        RailDirection.South,
        RailDirection.West
    };

    [Fact]
    public void Slot_PackUnpack_RoundTripsEveryCombination()
    {
        foreach (RailDirection? slot0 in Choices)
        {
            foreach (RailDirection? slot1 in Choices)
            {
                foreach (RailDirection? slot2 in Choices)
                {
                    RailBranch branch = default;
                    branch.SetSlot(0, slot0);
                    branch.SetSlot(1, slot1);
                    branch.SetSlot(2, slot2);

                    RailBranch restored = RailBranch.FromPacked(branch.Packed);

                    Assert.Equal(slot0, restored.Slot(0));
                    Assert.Equal(slot1, restored.Slot(1));
                    Assert.Equal(slot2, restored.Slot(2));
                }
            }
        }
    }

    [Fact]
    public void Packed_EmptyBranch_IsZero()
    {
        // 地图组件把 0 当作"这格没有分岔数据"，所以"三出口全空"必须正好打包成 0，
        // 否则每个新造的道岔都会在存档里留下一格没必要的记录。
        RailBranch branch = default;

        Assert.True(branch.IsEmpty);
        Assert.Equal(0, branch.Packed);
    }

    [Fact]
    public void Packed_Layout_IsStable()
    {
        // 这一格 int 会进存档，位序不能随便动：出口 i 占 bit (3i .. 3i+2)，0 = 留空、1-4 = 北东南西。
        RailBranch branch = default;
        branch.SetSlot(0, RailDirection.North);
        branch.SetSlot(1, RailDirection.East);
        branch.SetSlot(2, RailDirection.South);

        Assert.Equal((1 << 0) | (2 << 3) | (3 << 6), branch.Packed);
    }

    [Fact]
    public void SetSlot_OutOfRangeIndex_IsIgnored()
    {
        RailBranch branch = default;
        branch.SetSlot(0, RailDirection.West);

        branch.SetSlot(-1, RailDirection.North);
        branch.SetSlot(RailBranch.SlotCount, RailDirection.North);

        Assert.Equal(4, branch.Packed);
        Assert.Null(branch.Slot(-1));
        Assert.Null(branch.Slot(RailBranch.SlotCount));
    }

    [Fact]
    public void Slot_UnknownEncodedValue_ReadsAsEmpty()
    {
        // 5-7 是没用的编码（只用了 0-4）：将来格式若变化，旧版本读到也不该乱走，按留空处理。
        RailBranch branch = RailBranch.FromPacked(5 | (6 << 3) | (7 << 6));

        Assert.Null(branch.Slot(0));
        Assert.Null(branch.Slot(1));
        Assert.Null(branch.Slot(2));
        Assert.True(branch.IsEmpty);
    }

    [Fact]
    public void TryResolve_EmptySlot_WithIncoming_FallsBackToIncoming()
    {
        // 出口留空 = 没有这条支线：机械体按进入方向直行通过。
        RailBranch branch = default;

        bool resolved = branch.TryResolve(1, true, RailDirection.East, out RailDirection direction);

        Assert.True(resolved);
        Assert.Equal(RailDirection.East, direction);
    }

    [Fact]
    public void TryResolve_EmptySlot_WithoutIncoming_ReturnsFalse()
    {
        // 没有进入方向（例如被开发者模式直接放在节点上）就什么都不做。
        RailBranch branch = default;

        bool resolved = branch.TryResolve(1, false, RailDirection.East, out _);

        Assert.False(resolved);
    }

    [Fact]
    public void TryResolve_SetSlot_IgnoresIncoming()
    {
        RailBranch branch = default;
        branch.SetSlot(2, RailDirection.South);

        bool resolved = branch.TryResolve(2, true, RailDirection.East, out RailDirection direction);

        Assert.True(resolved);
        Assert.Equal(RailDirection.South, direction);
    }

    [Fact]
    public void TryResolve_SetSlot_WithoutIncoming_StillResolves()
    {
        RailBranch branch = default;
        branch.SetSlot(0, RailDirection.West);

        bool resolved = branch.TryResolve(0, false, default, out RailDirection direction);

        Assert.True(resolved);
        Assert.Equal(RailDirection.West, direction);
    }

    [Fact]
    public void CompareOutput_LowerEqualHigher_MapsToZeroOneTwo()
    {
        Assert.Equal(0, RailSwitchMath.CompareOutput(29f, 30f));
        Assert.Equal(1, RailSwitchMath.CompareOutput(30f, 30f));
        Assert.Equal(2, RailSwitchMath.CompareOutput(31f, 30f));
    }

    [Fact]
    public void CompareOutput_NegativeValues_StillOrdered()
    {
        Assert.Equal(0, RailSwitchMath.CompareOutput(-5f, 0f));
        Assert.Equal(1, RailSwitchMath.CompareOutput(0f, 0f));
        Assert.Equal(2, RailSwitchMath.CompareOutput(5f, 0f));
    }

    [Fact]
    public void ItemOutput_MatchOtherEmpty_MapsToZeroOneTwo()
    {
        Assert.Equal(0, RailSwitchMath.ItemOutput(true, true));
        Assert.Equal(1, RailSwitchMath.ItemOutput(true, false));
        Assert.Equal(2, RailSwitchMath.ItemOutput(false, false));
    }

    [Fact]
    public void ItemOutput_EmptyHands_IsEmptyEvenIfMatchesSomehowTrue()
    {
        // 空手时"匹配"没有意义：清单判据必须把空手单独分到出口 2，否则空手回程会被当成"清单内"。
        Assert.Equal(2, RailSwitchMath.ItemOutput(false, true));
    }
}
