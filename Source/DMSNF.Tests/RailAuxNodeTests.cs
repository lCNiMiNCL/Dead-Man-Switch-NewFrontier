namespace DMSNF.Tests;

/// <summary>
/// 附加层一格的打包：节点种类 + 道岔三个出口塞进同一个 int。
/// 这层同样进存档，而且种类位和出口位挨着——错一位就会让"充电节点"被读成"道岔"或者出口串位。
/// </summary>
public class RailAuxNodeTests
{
    private static readonly RailAuxKind[] Kinds =
    {
        RailAuxKind.None,
        RailAuxKind.Branch,
        RailAuxKind.Charge
    };

    private static readonly RailDirection?[] Choices =
    {
        null,
        RailDirection.North,
        RailDirection.East,
        RailDirection.South,
        RailDirection.West
    };

    [Fact]
    public void PackUnpack_RoundTripsKindAndEverySlotCombination()
    {
        foreach (RailAuxKind kind in Kinds)
        {
            foreach (RailDirection? slot0 in Choices)
            {
                foreach (RailDirection? slot1 in Choices)
                {
                    foreach (RailDirection? slot2 in Choices)
                    {
                        RailAuxNode node = default;
                        node.Kind = kind;
                        node.SetSlot(0, slot0);
                        node.SetSlot(1, slot1);
                        node.SetSlot(2, slot2);

                        RailAuxNode restored = RailAuxNode.FromPacked(node.Packed);

                        Assert.Equal(kind, restored.Kind);
                        Assert.Equal(slot0, restored.Slot(0));
                        Assert.Equal(slot1, restored.Slot(1));
                        Assert.Equal(slot2, restored.Slot(2));
                    }
                }
            }
        }
    }

    [Fact]
    public void Pack_KindBitsSurviveLaterSlotEdits()
    {
        // 先装好种类、再改出口：种类位不能被出口写入顺手抹掉，
        // 也不能因为"整段 int 直接或上去"而和旧种类位或出第三种取值。
        RailAuxNode node = RailAuxNode.FromPacked(2 << 9);
        Assert.Equal(RailAuxKind.Charge, node.Kind);

        node.Kind = RailAuxKind.Branch;
        node.SetSlot(1, RailDirection.West);

        RailAuxNode restored = RailAuxNode.FromPacked(node.Packed);
        Assert.Equal(RailAuxKind.Branch, restored.Kind);
        Assert.Equal(RailDirection.West, restored.Slot(1));
        Assert.Null(restored.Slot(0));
        Assert.Null(restored.Slot(2));
    }

    [Fact]
    public void Packed_Layout_IsStable()
    {
        // 出口沿用 RailBranch 的位序（0-8），种类在 bit9-10。
        RailAuxNode node = default;
        node.Kind = RailAuxKind.Charge;

        Assert.Equal(2 << 9, node.Packed);

        node.Kind = RailAuxKind.Branch;
        node.SetSlot(0, RailDirection.North);

        Assert.Equal((1 << 0) | (1 << 9), node.Packed);
    }

    [Fact]
    public void IsEmpty_OnlyWhenKindIsNoneAndNoSlotSet()
    {
        RailAuxNode node = default;
        Assert.True(node.IsEmpty);
        Assert.Equal(0, node.Packed);

        // 充电节点没有出口，但它是"有内容"的——主层的附加层标志指着它，读出来必须还是充电节点
        node.Kind = RailAuxKind.Charge;
        Assert.False(node.IsEmpty);

        RailAuxNode branch = default;
        branch.Kind = RailAuxKind.Branch;
        Assert.False(branch.IsEmpty);

        branch.SetSlot(2, RailDirection.South);
        Assert.False(branch.IsEmpty);
    }

    [Fact]
    public void TryResolve_DelegatesToBranchSlots()
    {
        RailAuxNode node = default;
        node.Kind = RailAuxKind.Branch;
        node.SetSlot(0, RailDirection.East);

        Assert.True(node.TryResolve(0, false, default, out RailDirection direction));
        Assert.Equal(RailDirection.East, direction);

        // 出口留空 → 沿用进入方向；没有进入方向就不接管
        Assert.True(node.TryResolve(1, true, RailDirection.North, out RailDirection inherited));
        Assert.Equal(RailDirection.North, inherited);
        Assert.False(node.TryResolve(1, false, RailDirection.North, out _));
    }
}
