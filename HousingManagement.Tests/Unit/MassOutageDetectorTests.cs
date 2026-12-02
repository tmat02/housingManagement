using HousingManagement.Models;
using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class MassOutageDetectorTests
{
    private static readonly DateTime T0 = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    private static OutageSnapshot Snap(int id, string title, string address, DateTime createdAt, int estateId = 1, string description = "") =>
        new(id, estateId, title, description, address, createdAt);

    [Theory]
    [InlineData("Brak prądu na klatce", OutageKind.Electricity)]
    [InlineData("Nie ma wody od rana", OutageKind.Water)]
    [InlineData("Awaria ogrzewania w całym bloku", OutageKind.Heating)]
    [InlineData("Brak gazu w kuchni", OutageKind.Gas)]
    public void Classify_recognizes_utility_outages(string title, OutageKind expected)
    {
        Assert.Equal(expected, MassOutageDetector.Classify(title, ""));
    }

    [Theory]
    [InlineData("Zepsute oświetlenie")]
    [InlineData("Hałas w nocy")]
    public void Classify_ignores_other_problems(string title)
    {
        Assert.Null(MassOutageDetector.Classify(title, ""));
    }

    [Fact]
    public void Classify_looks_at_the_description_too()
    {
        Assert.Equal(OutageKind.Water, MassOutageDetector.Classify("Problem", "Od rana brak wody w całym bloku"));
    }

    [Fact]
    public void Three_similar_reports_for_one_building_within_24h_form_an_outage()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu na 2 piętrze", "Kwiatowa 5", T0.AddHours(1)),
            Snap(3, "Nie ma prądu", "Kwiatowa 5", T0.AddHours(5))
        };

        var outage = Assert.Single(MassOutageDetector.Detect(incidents));

        Assert.Equal(OutageKind.Electricity, outage.Kind);
        Assert.Equal(3, outage.Count);
        Assert.Equal(new[] { 1, 2, 3 }, outage.IncidentIds);
    }

    [Fact]
    public void Two_reports_are_not_enough()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu", "Kwiatowa 5", T0.AddHours(1))
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Reports_spread_over_more_than_24h_do_not_form_an_outage()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu", "Kwiatowa 5", T0.AddHours(20)),
            Snap(3, "Brak prądu", "Kwiatowa 5", T0.AddHours(45))
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Only_reports_inside_the_24h_window_are_members()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu", "Kwiatowa 5", T0.AddHours(1)),
            Snap(3, "Brak prądu", "Kwiatowa 5", T0.AddHours(2)),
            Snap(4, "Brak prądu", "Kwiatowa 5", T0.AddHours(50))
        };

        var outage = Assert.Single(MassOutageDetector.Detect(incidents));

        Assert.Equal(new[] { 1, 2, 3 }, outage.IncidentIds);
    }

    [Fact]
    public void Different_kinds_of_outage_are_not_mixed()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu", "Kwiatowa 5", T0.AddHours(1)),
            Snap(3, "Brak wody", "Kwiatowa 5", T0.AddHours(2))
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Different_buildings_are_not_mixed()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0),
            Snap(2, "Brak prądu", "Kwiatowa 7", T0.AddHours(1)),
            Snap(3, "Brak prądu", "Polna 2", T0.AddHours(2))
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Different_estates_are_not_mixed()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "Kwiatowa 5", T0, estateId: 1),
            Snap(2, "Brak prądu", "Kwiatowa 5", T0.AddHours(1), estateId: 2),
            Snap(3, "Brak prądu", "Kwiatowa 5", T0.AddHours(2), estateId: 1)
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Address_decorations_do_not_split_a_building()
    {
        var incidents = new[]
        {
            Snap(1, "Brak wody", "ul. Kwiatowa 5", T0),
            Snap(2, "Brak wody", "Kwiatowa 5", T0.AddHours(1)),
            Snap(3, "Brak wody", "KWIATOWA 5", T0.AddHours(2))
        };

        Assert.Single(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Reports_without_an_address_are_ignored()
    {
        var incidents = new[]
        {
            Snap(1, "Brak prądu", "", T0),
            Snap(2, "Brak prądu", "", T0.AddHours(1)),
            Snap(3, "Brak prądu", "", T0.AddHours(2))
        };

        Assert.Empty(MassOutageDetector.Detect(incidents));
    }

    [Fact]
    public void Biggest_outage_comes_first()
    {
        var incidents = new List<OutageSnapshot>
        {
            Snap(1, "Brak wody", "Kwiatowa 5", T0),
            Snap(2, "Brak wody", "Kwiatowa 5", T0.AddHours(1)),
            Snap(3, "Brak wody", "Kwiatowa 5", T0.AddHours(2)),
            Snap(4, "Brak prądu", "Polna 2", T0),
            Snap(5, "Brak prądu", "Polna 2", T0.AddHours(1)),
            Snap(6, "Brak prądu", "Polna 2", T0.AddHours(2)),
            Snap(7, "Brak prądu", "Polna 2", T0.AddHours(3))
        };

        var outages = MassOutageDetector.Detect(incidents);

        Assert.Equal(2, outages.Count);
        Assert.Equal(4, outages[0].Count);
    }
}
