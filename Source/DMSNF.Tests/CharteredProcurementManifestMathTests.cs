using System.Collections.Generic;
using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class CharteredProcurementManifestMathTests
{
    [Fact]
    public void IsSatisfied_ExactItemsAndCounts_ReturnsTrue()
    {
        Dictionary<string, int> stock = new Dictionary<string, int>
        {
            ["ComponentFireControl"] = 6,
            ["Neurocomputer"] = 4,
        };

        bool result = CharteredProcurementManifestMath.IsSatisfied(
            BuildRequirements(("ComponentFireControl", 6), ("Neurocomputer", 4)),
            defName => stock[defName]);

        Assert.True(result);
    }

    [Fact]
    public void IsSatisfied_SimilarItemCannotSubstitute_ReturnsFalse()
    {
        Dictionary<string, int> stock = new Dictionary<string, int>
        {
            ["ComponentIndustrial"] = 100,
            ["ComponentFireControl"] = 5,
        };

        bool result = CharteredProcurementManifestMath.IsSatisfied(
            BuildRequirements(("ComponentFireControl", 6)),
            defName => stock.TryGetValue(defName, out int count) ? count : 0);

        Assert.False(result);
    }

    [Fact]
    public void IsSatisfied_OneMissingLine_ReturnsFalse()
    {
        Dictionary<string, int> stock = new Dictionary<string, int>
        {
            ["ComponentFireControl"] = 6,
            ["Neurocomputer"] = 3,
        };

        bool result = CharteredProcurementManifestMath.IsSatisfied(
            BuildRequirements(("ComponentFireControl", 6), ("Neurocomputer", 4)),
            defName => stock[defName]);

        Assert.False(result);
    }

    [Fact]
    public void IsSatisfied_ExtraUnrelatedStockDoesNotCompensate_ReturnsFalse()
    {
        Dictionary<string, int> stock = new Dictionary<string, int>
        {
            ["Steel"] = 10000,
        };

        bool result = CharteredProcurementManifestMath.IsSatisfied(
            BuildRequirements(("ComponentFireControl", 1)),
            defName => stock.TryGetValue(defName, out int count) ? count : 0);

        Assert.False(result);
    }

    private static List<KeyValuePair<string, int>> BuildRequirements(params (string DefName, int Count)[] lines)
    {
        List<KeyValuePair<string, int>> result = new List<KeyValuePair<string, int>>();
        for (int i = 0; i < lines.Length; i++)
        {
            result.Add(new KeyValuePair<string, int>(lines[i].DefName, lines[i].Count));
        }

        return result;
    }
}
