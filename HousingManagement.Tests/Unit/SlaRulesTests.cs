using HousingManagement.Models;
using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class SlaRulesTests
{
    private static readonly DateTime Created = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(IncidentPriority.Critical, 4)]
    [InlineData(IncidentPriority.High, 48)]
    [InlineData(IncidentPriority.Normal, 168)]
    [InlineData(IncidentPriority.Low, 336)]
    public void Limit_depends_on_priority(IncidentPriority priority, double expectedHours)
    {
        Assert.Equal(TimeSpan.FromHours(expectedHours), SlaRules.Limit(priority));
    }

    [Fact]
    public void Deadline_is_creation_time_plus_limit()
    {
        Assert.Equal(Created.AddHours(4), SlaRules.Deadline(IncidentPriority.Critical, Created));
    }

    [Fact]
    public void Incident_is_not_overdue_exactly_at_deadline_but_is_after_it()
    {
        var deadline = Created.AddHours(4);

        Assert.False(SlaRules.IsOverdue(IncidentPriority.Critical, IncidentStatus.Created, Created, deadline));
        Assert.True(SlaRules.IsOverdue(IncidentPriority.Critical, IncidentStatus.Created, Created, deadline.AddMinutes(1)));
    }

    [Theory]
    [InlineData(IncidentStatus.Created, true)]
    [InlineData(IncidentStatus.InProgress, true)]
    [InlineData(IncidentStatus.Resolved, false)]
    [InlineData(IncidentStatus.Cancelled, false)]
    public void Only_open_incidents_can_be_overdue(IncidentStatus status, bool expectedOverdue)
    {
        var farFuture = Created.AddDays(365);

        Assert.Equal(expectedOverdue, SlaRules.IsOverdue(IncidentPriority.Low, status, Created, farFuture));
    }

    [Fact]
    public void Overdue_check_for_incident_uses_effective_priority()
    {
        var incident = new Incident { Priority = IncidentPriority.Normal, Status = IncidentStatus.Created, CreatedAt = Created };
        var fiveHoursLater = Created.AddHours(5);

        Assert.False(SlaRules.IsOverdue(incident, fiveHoursLater));               // Normalny = 7 dni

        incident.EffectivePriorityOverride = IncidentPriority.Critical;            // awaria zbiorcza / podniesienie
        Assert.True(SlaRules.IsOverdue(incident, fiveHoursLater));                // Krytyczny = 4 h
    }

    [Fact]
    public void Remaining_is_negative_after_deadline()
    {
        var remaining = SlaRules.Remaining(IncidentPriority.Critical, Created, Created.AddHours(5));

        Assert.Equal(TimeSpan.FromHours(-1), remaining);
    }

    [Theory]
    [InlineData(27, 0, "1 d 3 h")]
    [InlineData(2, 30, "2 h 30 min")]
    [InlineData(0, 5, "5 min")]
    [InlineData(0, 0, "1 min")]
    public void Format_is_human_readable(int hours, int minutes, string expected)
    {
        Assert.Equal(expected, SlaRules.Format(new TimeSpan(hours, minutes, 0)));
    }

    [Fact]
    public void Format_ignores_sign()
    {
        Assert.Equal("1 d 3 h", SlaRules.Format(-new TimeSpan(27, 0, 0)));
    }
}
