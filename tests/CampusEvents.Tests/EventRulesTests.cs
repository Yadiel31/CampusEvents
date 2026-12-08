using CampusEvents.Models;
using CampusEvents.Services;
using Xunit;

namespace CampusEvents.Tests;

public sealed class EventRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(EventStatus.Published, 1, 0, false, RegistrationDecision.Allowed)]
    [InlineData(EventStatus.Published, 1, 0, true, RegistrationDecision.Duplicate)]
    [InlineData(EventStatus.Published, 1, 1, false, RegistrationDecision.Full)]
    [InlineData(EventStatus.Published, 0, 0, false, RegistrationDecision.NotOpen)]
    [InlineData(EventStatus.Draft, 1, 0, false, RegistrationDecision.NotOpen)]
    [InlineData(EventStatus.Cancelled, 1, 0, false, RegistrationDecision.NotOpen)]
    public void Registration_EnforcesEligibility(EventStatus status, int hours, int count,
        bool duplicate, RegistrationDecision expected) =>
        Assert.Equal(expected, EventRules.Registration(status, Now.AddHours(hours), Now, 1, count, duplicate));

    [Fact]
    public void Lifecycle_RejectsInvalidTransitions()
    {
        Assert.True(EventRules.CanPublish(EventStatus.Draft, Now.AddHours(1), Now));
        Assert.False(EventRules.CanPublish(EventStatus.Cancelled, Now.AddHours(1), Now));
        Assert.False(EventRules.CanCancel(EventStatus.Published, Now, Now));
        Assert.False(EventRules.CanDelete(EventStatus.Draft, 1));
    }
}
