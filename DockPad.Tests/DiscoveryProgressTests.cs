using System.Text.Json;
using DockPad.Models;

namespace DockPad.Tests;

public class DiscoveryProgressTests
{
    [Fact]
    public void DefautsEtTransition_Idempotente()
    {
        var state = new AppSettings().Discovery;
        Assert.False(state.Collapsed);
        Assert.False(state.Dismissed);
        Assert.Empty(state.Completed);
        Assert.True(state.Complete("O2"));
        Assert.False(state.Complete("O2"));
        Assert.False(state.Complete("O99"));
        Assert.False(state.Complete("O02"));
        Assert.Equal(1, state.Count(DiscoveryProgress.VisibleSteps(false, false)));
    }

    [Fact]
    public void Decocher_RetireLEtape()
    {
        var state = new DiscoveryProgress();
        state.Complete("O3");
        Assert.True(state.Uncomplete("O3"));
        Assert.False(state.Uncomplete("O3"));
        Assert.Empty(state.Completed);
    }

    [Theory]
    [InlineData(false, false, 10)]
    [InlineData(true, false, 11)]
    [InlineData(true, true, 12)]
    [InlineData(false, true, 10)]
    public void EtapesConditionnelles(bool ai, bool claude, int count) => Assert.Equal(count, DiscoveryProgress.VisibleSteps(ai, claude).Count);

    [Theory]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"collapsed\":\"bad\",\"completed\":42}")]
    public void SectionInconnueOuMalTypee_ReprendLesDefauts(string json)
    {
        var state = JsonSerializer.Deserialize<DiscoveryProgress>(json)!;
        Assert.False(state.Dismissed);
        Assert.False(state.Collapsed);
        Assert.Empty(state.Completed);
    }

    [Fact]
    public void LectureFiltreLesIdentifiants_EtAllerRetour()
    {
        var state = JsonSerializer.Deserialize<DiscoveryProgress>("{\"collapsed\":true,\"dismissed\":true,\"completed\":[\"O2\",\"o2\",\"O12\",\"O99\",null,42],\"future\":{}}")!;
        Assert.True(state.Collapsed);
        Assert.True(state.Dismissed);
        Assert.Equal(2, state.Completed.Count);
        Assert.Equal(1, state.Count(DiscoveryProgress.VisibleSteps(false, false)));
        var restored = JsonSerializer.Deserialize<DiscoveryProgress>(JsonSerializer.Serialize(state))!;
        Assert.Equal(state.Completed.Order(), restored.Completed.Order());
        Assert.True(restored.Dismissed);
    }
}
