using Project.Api.Services;
using Xunit;

namespace Project.UnitTests.Help;

public class NameMaskTests
{
    [Theory]
    [InlineData("Gulbė", "G_lb_")]
    [InlineData("Didysis", "D_dy_is")]
    [InlineData("Ąžuolinė", "Ą_uo_in_")]
    public void Hide_WithOneWord_KeepsTheFirstLetterAndReplacesEveryThirdLetter(string name, string expected)
    {
        var hidden = NameMask.Hide(name);

        Assert.Equal(expected, hidden);
    }

    [Fact]
    public void Hide_WithSeveralWords_KeepsTheFirstLetterOfEveryWordAndTheSpaces()
    {
        var hidden = NameMask.Hide("Pilkoji pelėda");

        Assert.Equal("P_lk_ji p_lė_a", hidden);
    }

    [Theory]
    [InlineData("A", "A")]
    [InlineData("Ir", "I_")]
    [InlineData("", "")]
    public void Hide_WithAShortName_KeepsTheFirstLetter(string name, string expected)
    {
        Assert.Equal(expected, NameMask.Hide(name));
    }

    [Fact]
    public void Hide_WithAHyphen_KeepsTheHyphenAndDoesNotCountIt()
    {
        var hidden = NameMask.Hide("ab-cd");

        Assert.Equal("a_-cd", hidden);
    }

    [Fact]
    public void Hide_WithTheSameNameTwice_ReturnsTheSameResult()
    {
        Assert.Equal(NameMask.Hide("Paprastoji kielė"), NameMask.Hide("Paprastoji kielė"));
    }

    [Fact]
    public void Hide_WithALongName_ReplacesAboutOneThirdOfTheLetters()
    {
        var hidden = NameMask.Hide("Paprastasis kikilis");

        var letters = hidden.Count(char.IsLetter) + hidden.Count(c => c == '_');
        var hiddenCount = hidden.Count(c => c == '_');
        Assert.InRange(hiddenCount / (double)letters, 0.25, 0.45);
    }
}
