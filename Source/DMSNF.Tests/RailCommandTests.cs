namespace DMSNF.Tests;

/// <summary>
/// 单格指令的字节打包。这个字节是存档格式的一部分（稀疏存盘直接存它的值），
/// 而附加层标志（bit6）是后加的——位序一旦动了，旧存档里的轨道就会读成别的指令。
/// 道岔与充电节点用的是同一个标志位，区别在附加层里（见 RailAuxNodeTests）。
/// </summary>
public class RailCommandTests
{
    [Fact]
    public void Pack_Unpack_RoundTripsEveryKindAndDirection()
    {
        foreach (RailCommandKind kind in new[]
                 {
                     RailCommandKind.DirectionalRail,
                     RailCommandKind.LoadStation,
                     RailCommandKind.UnloadStation,
                     RailCommandKind.WorkTile,
                     RailCommandKind.Branch,
                     RailCommandKind.ChargeStation
                 })
        {
            foreach (RailDirection direction in new[]
                     {
                         RailDirection.North,
                         RailDirection.East,
                         RailDirection.South,
                         RailDirection.West
                     })
            {
                RailCommand command = RailCommand.ForKind(kind, direction);

                Assert.True(RailCommand.TryUnpack(command.Pack(), out RailCommand restored));
                Assert.Equal(command.direction, restored.direction);
                Assert.Equal(command.inheritDirection, restored.inheritDirection);
                Assert.Equal(command.load, restored.load);
                Assert.Equal(command.unload, restored.unload);
                Assert.Equal(command.work, restored.work);
                Assert.Equal(command.aux, restored.aux);
            }
        }
    }

    [Fact]
    public void Pack_Layout_IsStable()
    {
        // bit0-1 方向、bit2 沿用上一格方向、bit3 装货、bit4 卸货、bit5 干活、bit6 附加层、bit7 有效位。
        Assert.Equal(0x80, RailCommand.ForKind(RailCommandKind.DirectionalRail, RailDirection.North).Pack());
        Assert.Equal(0x80 | 0x01 | 0x04 | 0x08,
            RailCommand.ForKind(RailCommandKind.LoadStation, RailDirection.East).Pack());
        Assert.Equal(0x80 | 0x02 | 0x04 | 0x10,
            RailCommand.ForKind(RailCommandKind.UnloadStation, RailDirection.South).Pack());
        Assert.Equal(0x80 | 0x03 | 0x04 | 0x20,
            RailCommand.ForKind(RailCommandKind.WorkTile, RailDirection.West).Pack());
        Assert.Equal(0x80 | 0x00 | 0x04 | 0x40,
            RailCommand.ForKind(RailCommandKind.Branch, RailDirection.North).Pack());
        Assert.Equal(0x80 | 0x00 | 0x04 | 0x40,
            RailCommand.ForKind(RailCommandKind.ChargeStation, RailDirection.North).Pack());
    }

    [Fact]
    public void Unpack_EmptyCell_IsNotACommand()
    {
        Assert.False(RailCommand.TryUnpack(0, out _));
    }

    [Fact]
    public void AuxNodes_WalkStraightByDefaultAndCarryNoStationFlag()
    {
        // 道岔与充电节点在主层字节里长得一样：都只带"附加层"标志、沿用上一格方向，
        // 到底是哪一种由附加层的种类位决定（RailAuxKind）。
        RailCommand branch = RailCommand.ForKind(RailCommandKind.Branch, RailDirection.North);
        RailCommand charge = RailCommand.ForKind(RailCommandKind.ChargeStation, RailDirection.North);

        Assert.Equal(branch.Pack(), charge.Pack());

        foreach (RailCommand command in new[] { branch, charge })
        {
            Assert.True(command.inheritDirection);
            Assert.True(command.aux);
            Assert.False(command.load);
            Assert.False(command.unload);
            Assert.False(command.work);
        }
    }
}
