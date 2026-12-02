using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class DuplicateDetectorTests
{
    private static IncidentSnapshot Snap(int id, string title, string address, string location) =>
        new(id, title, address, location);

    [Fact]
    public void Same_address_place_and_similar_title_is_a_duplicate()
    {
        var candidate = Snap(0, "Nie działa oświetlenie na klatce", "ul. Kwiatowa 5", "klatka B");
        var existing = new[] { Snap(1, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "Klatka B") };

        var result = DuplicateDetector.Find(candidate, existing);

        var match = Assert.Single(result);
        Assert.Equal(1, match.Id);
        Assert.True(match.Score >= DuplicateDetector.TitleThreshold);
    }

    [Fact]
    public void Different_address_is_not_a_duplicate()
    {
        var candidate = Snap(0, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "klatka B");
        var existing = new[] { Snap(1, "Zepsute oświetlenie na klatce", "Kwiatowa 7", "klatka B") };

        Assert.Empty(DuplicateDetector.Find(candidate, existing));
    }

    [Fact]
    public void Same_address_but_different_place_is_not_a_duplicate()
    {
        var candidate = Snap(0, "Zepsute oświetlenie", "Kwiatowa 5", "garaż");
        var existing = new[] { Snap(1, "Zepsute oświetlenie", "Kwiatowa 5", "klatka B") };

        Assert.Empty(DuplicateDetector.Find(candidate, existing));
    }

    [Fact]
    public void Same_place_but_different_problem_is_not_a_duplicate()
    {
        var candidate = Snap(0, "Cieknący kran w łazience", "Kwiatowa 5", "klatka B");
        var existing = new[] { Snap(1, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "klatka B") };

        Assert.Empty(DuplicateDetector.Find(candidate, existing));
    }

    [Fact]
    public void Address_decorations_and_word_order_do_not_matter()
    {
        Assert.Equal(DuplicateDetector.AddressKey("ul. Kwiatowa 5"), DuplicateDetector.AddressKey("Kwiatowa 5"));
        Assert.Equal(DuplicateDetector.AddressKey("Os. Słoneczne 12"), DuplicateDetector.AddressKey("12 słoneczne"));
    }

    [Fact]
    public void Incident_is_not_a_duplicate_of_itself()
    {
        var self = Snap(5, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "klatka B");

        Assert.Empty(DuplicateDetector.Find(self, new[] { self }));
    }

    [Fact]
    public void Empty_address_never_matches()
    {
        var candidate = Snap(0, "Zepsute oświetlenie", "", "klatka B");
        var existing = new[] { Snap(1, "Zepsute oświetlenie", "", "klatka B") };

        Assert.Empty(DuplicateDetector.Find(candidate, existing));
    }

    [Fact]
    public void Results_are_ordered_by_similarity_descending()
    {
        var candidate = Snap(0, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "klatka B");
        var existing = new[]
        {
            Snap(1, "Nie działa oświetlenie na klatce", "Kwiatowa 5", "klatka B"), // ~0.5
            Snap(2, "Zepsute oświetlenie na klatce", "Kwiatowa 5", "klatka B")     // 1.0
        };

        var result = DuplicateDetector.Find(candidate, existing);

        Assert.Equal(new[] { 2, 1 }, result.Select(r => r.Id));
    }
}
