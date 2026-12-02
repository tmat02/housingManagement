using HousingManagement.Models;
using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class WorkerAssignmentRulesTests
{
    private static WorkerLoad W(int id, string name, WorkerSpecialty specialty, int open) => new(id, name, specialty, open);

    [Theory]
    [InlineData("Przeciek z rury w piwnicy", WorkerSpecialty.Plumber)]
    [InlineData("Nie działa winda", WorkerSpecialty.Elevator)]
    [InlineData("Przepalona żarówka na klatce", WorkerSpecialty.Electrician)]
    [InlineData("Zapach gazu w kuchni", WorkerSpecialty.Gas)]
    [InlineData("Koszenie trawnika przy placu zabaw", WorkerSpecialty.Grounds)]
    [InlineData("Hałas w nocy", WorkerSpecialty.General)]
    public void Specialty_is_detected_from_keywords(string title, WorkerSpecialty expected)
    {
        Assert.Equal(expected, WorkerAssignmentRules.DetectSpecialty(title, "").Specialty);
    }

    [Fact]
    public void Specialty_with_more_matches_wins()
    {
        var result = WorkerAssignmentRules.DetectSpecialty("Brak prądu, żarówka i gniazdko, a do tego gaz", "");

        Assert.Equal(WorkerSpecialty.Electrician, result.Specialty);
    }

    [Fact]
    public void Tie_is_resolved_in_favour_of_the_more_dangerous_specialty()
    {
        Assert.Equal(WorkerSpecialty.Gas, WorkerAssignmentRules.DetectSpecialty("Gaz i prąd", "").Specialty);
    }

    [Fact]
    public void No_workers_gives_no_suggestion()
    {
        Assert.Null(WorkerAssignmentRules.Suggest("Przeciek z rury", "", Array.Empty<WorkerLoad>()));
    }

    [Fact]
    public void Picks_least_loaded_worker_with_matching_specialty()
    {
        var workers = new[]
        {
            W(1, "Hydraulik Zajęty", WorkerSpecialty.Plumber, 3),
            W(2, "Hydraulik Wolny", WorkerSpecialty.Plumber, 1),
            W(3, "Elektryk Wolny", WorkerSpecialty.Electrician, 0)
        };

        var s = WorkerAssignmentRules.Suggest("Przeciek z rury w piwnicy", "", workers);

        Assert.NotNull(s);
        Assert.Equal(2, s!.WorkerId);
        Assert.True(s.ExactMatch);
    }

    [Fact]
    public void Falls_back_to_least_loaded_general_worker_when_nobody_matches()
    {
        var workers = new[]
        {
            W(1, "Ogólny Zajęty", WorkerSpecialty.General, 2),
            W(2, "Ogólny Wolny", WorkerSpecialty.General, 0),
            W(3, "Elektryk", WorkerSpecialty.Electrician, 0)
        };

        var s = WorkerAssignmentRules.Suggest("Przeciek z rury", "", workers);

        Assert.Equal(2, s!.WorkerId);
        Assert.False(s.ExactMatch);
    }

    [Fact]
    public void Falls_back_to_anyone_when_there_is_no_matching_or_general_worker()
    {
        var workers = new[]
        {
            W(1, "Elektryk A", WorkerSpecialty.Electrician, 5),
            W(2, "Elektryk B", WorkerSpecialty.Electrician, 1)
        };

        var s = WorkerAssignmentRules.Suggest("Przeciek z rury", "", workers);

        Assert.Equal(2, s!.WorkerId);
        Assert.False(s.ExactMatch);
    }

    [Fact]
    public void Equal_load_is_resolved_alphabetically()
    {
        var workers = new[]
        {
            W(1, "Jan Kowalski", WorkerSpecialty.Plumber, 0),
            W(2, "Anna Nowak", WorkerSpecialty.Plumber, 0)
        };

        var s = WorkerAssignmentRules.Suggest("Przeciek z rury", "", workers);

        Assert.Equal(2, s!.WorkerId);
    }

    [Fact]
    public void Suggestion_exposes_the_reasons()
    {
        var s = WorkerAssignmentRules.Suggest("Przeciek z rury", "", new[] { W(1, "Jan Hydraulik", WorkerSpecialty.Plumber, 0) });

        Assert.Contains("przeciek", s!.Reasons);
    }
}
