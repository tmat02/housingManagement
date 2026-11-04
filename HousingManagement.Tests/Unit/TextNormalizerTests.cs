using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class TextNormalizerTests
{
    [Fact]
    public void Normalize_removes_polish_diacritics_and_lowercases()
    {
        Assert.Equal("zazolc gesla jazn", TextNormalizer.Normalize("Zażółć GĘŚLĄ jaźń"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_returns_empty_for_blank_input(string? input)
    {
        Assert.Equal("", TextNormalizer.Normalize(input));
    }

    [Fact]
    public void Tokens_splits_on_non_alphanumeric_characters()
    {
        Assert.Equal(new[] { "ul", "kwiatowa", "5", "7" }, TextNormalizer.Tokens("Ul. Kwiatowa 5/7"));
    }
}
