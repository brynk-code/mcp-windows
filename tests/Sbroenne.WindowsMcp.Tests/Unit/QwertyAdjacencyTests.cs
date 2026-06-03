using Sbroenne.WindowsMcp.Assessment;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class QwertyAdjacencyTests
{
    [Fact]
    public void AllSubstitutions_AreAlphabeticAdjacentAndNotSelf()
    {
        foreach (var (intended, adjacentKeys) in QwertyAdjacency.All)
        {
            Assert.True(char.IsAsciiLetter(intended));
            Assert.DoesNotContain(intended, adjacentKeys);

            foreach (var wrong in adjacentKeys)
            {
                Assert.True(char.IsAsciiLetter(wrong));
                Assert.True(QwertyAdjacency.IsAdjacentAlphabeticSubstitution(intended, wrong));
            }
        }
    }

    [Fact]
    public void IsAdjacentAlphabeticSubstitution_RejectsNonAdjacentAndNonAlphabetic()
    {
        Assert.False(QwertyAdjacency.IsAdjacentAlphabeticSubstitution('a', 'p'));
        Assert.False(QwertyAdjacency.IsAdjacentAlphabeticSubstitution('a', '1'));
        Assert.False(QwertyAdjacency.IsAdjacentAlphabeticSubstitution('a', 'a'));
    }
}
