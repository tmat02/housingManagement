using HousingManagement.Models;
using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class IncidentPriorityRulesTests
{
    [Theory]
    [InlineData("Zapach gazu na klatce B")]
    [InlineData("Pożar śmietnika")]
    [InlineData("Zalane piwnice")]
    [InlineData("Pękła rura w piwnicy")]
    [InlineData("Ktoś uwięziony w windzie")]
    [InlineData("Zwarcie w skrzynce elektrycznej")]
    public void Critical_keywords_give_critical_priority(string title)
    {
        Assert.Equal(IncidentPriority.Critical, IncidentPriorityRules.Suggest(title, "").Priority);
    }

    [Theory]
    [InlineData("Nie działa winda")]
    [InlineData("Brak prądu w budynku")]
    [InlineData("Przeciek na suficie")]
    [InlineData("Wybita szyba w drzwiach")]
    [InlineData("Zepsuty domofon")]
    [InlineData("Pleśń na ścianie")]
    [InlineData("Oblodzony chodnik")]
    public void High_keywords_give_high_priority(string title)
    {
        Assert.Equal(IncidentPriority.High, IncidentPriorityRules.Suggest(title, "").Priority);
    }

    [Theory]
    [InlineData("Graffiti na ścianie garażu")]
    [InlineData("Koszenie trawnika")]
    [InlineData("Brudna ławka przy wejściu")]
    [InlineData("Śmieci wokół śmietnika")]
    public void Cosmetic_keywords_give_low_priority(string title)
    {
        Assert.Equal(IncidentPriority.Low, IncidentPriorityRules.Suggest(title, "").Priority);
    }

    [Theory]
    [InlineData("Zepsute oświetlenie na klatce")]
    [InlineData("Hałas w nocy")]
    [InlineData("Gazon przed budynkiem")]        // "gazon" nie jest "gazem"
    [InlineData("Magazyn rowerowy zamknięty")]   // "magazyn" zawiera "gaz" w środku słowa
    public void No_keywords_give_normal_priority_and_no_false_positives(string title)
    {
        Assert.Equal(IncidentPriority.Normal, IncidentPriorityRules.Suggest(title, "").Priority);
    }

    [Fact]
    public void Highest_priority_wins_when_several_keywords_match()
    {
        Assert.Equal(IncidentPriority.High, IncidentPriorityRules.Suggest("Graffiti i brak prądu w garażu", "").Priority);
        Assert.Equal(IncidentPriority.Critical, IncidentPriorityRules.Suggest("Graffiti na ścianie, zapach gazu", "").Priority);
    }

    [Fact]
    public void Description_is_taken_into_account()
    {
        var result = IncidentPriorityRules.Suggest("Problem w kuchni", "Wyciek gazu przy kuchence");
        Assert.Equal(IncidentPriority.Critical, result.Priority);
    }

    [Fact]
    public void Reasons_contain_matched_keywords()
    {
        var result = IncidentPriorityRules.Suggest("Zapach gazu", "");
        Assert.Contains("gazu", result.Reasons);
    }

    [Fact]
    public void Null_input_gives_normal_priority()
    {
        var result = IncidentPriorityRules.Suggest(null, null);
        Assert.Equal(IncidentPriority.Normal, result.Priority);
        Assert.Empty(result.Reasons);
    }

    [Theory]
    [InlineData(IncidentPriority.Low, IncidentPriority.High)]
    [InlineData(IncidentPriority.Normal, IncidentPriority.High)]
    [InlineData(IncidentPriority.High, IncidentPriority.Critical)]
    [InlineData(IncidentPriority.Critical, IncidentPriority.Critical)]
    public void Escalate_raises_priority_by_one_level_with_minimum_high(IncidentPriority input, IncidentPriority expected)
    {
        Assert.Equal(expected, IncidentPriorityRules.Escalate(input));
    }
}
