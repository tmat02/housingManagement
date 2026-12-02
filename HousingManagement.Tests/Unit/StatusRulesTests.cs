using HousingManagement.Models;
using HousingManagement.Services;

namespace HousingManagement.Tests.Unit;

public class StatusRulesTests
{
    [Theory]
    [InlineData(IncidentStatus.Resolved, true)]
    [InlineData(IncidentStatus.Cancelled, true)]
    [InlineData(IncidentStatus.Created, false)]
    [InlineData(IncidentStatus.InProgress, false)]
    public void Only_resolved_and_cancelled_require_a_comment(IncidentStatus status, bool expected)
    {
        Assert.Equal(expected, StatusRules.RequiresComment(status));
    }

    [Theory]
    [InlineData(IncidentStatus.Resolved, null)]
    [InlineData(IncidentStatus.Resolved, "")]
    [InlineData(IncidentStatus.Cancelled, "   ")]
    public void Closing_without_a_comment_is_rejected(IncidentStatus next, string? comment)
    {
        Assert.NotNull(StatusRules.Validate(IncidentStatus.InProgress, next, comment));
    }

    [Theory]
    [InlineData(IncidentStatus.Resolved)]
    [InlineData(IncidentStatus.Cancelled)]
    public void Closing_with_a_comment_is_allowed(IncidentStatus next)
    {
        Assert.Null(StatusRules.Validate(IncidentStatus.InProgress, next, "Usterka naprawiona."));
    }

    [Fact]
    public void Moving_to_in_progress_does_not_require_a_comment()
    {
        Assert.Null(StatusRules.Validate(IncidentStatus.Created, IncidentStatus.InProgress, null));
    }

    [Fact]
    public void Keeping_the_same_closed_status_does_not_require_a_comment()
    {
        Assert.Null(StatusRules.Validate(IncidentStatus.Resolved, IncidentStatus.Resolved, null));
    }

    [Fact]
    public void Too_long_comment_is_rejected()
    {
        var tooLong = new string('a', StatusRules.MaxCommentLength + 1);

        Assert.NotNull(StatusRules.Validate(IncidentStatus.Created, IncidentStatus.Resolved, tooLong));
    }
}
