namespace Construction.Tests;

public sealed class PeopleTests : DatabaseTest
{
    private Builder Worker => All<Builder>().First();
    private Guid Skill => All<Specialty>().First().Id;

    [Fact]
    public void FutureBirth() =>
        Assert.Throws<ArgumentException>(() => People.Worker(Worker with { Birth = Today.AddDays(1) }, [Skill]));

    [Fact]
    public void ImpossibleExperience() =>
        Assert.Throws<ArgumentException>(() => People.Worker(Worker with { Birth = Today.AddYears(-20), Years = 7 }, [Skill]));

    [Fact]
    public void AcceptsExperienceOnBirthday()
    {
        var worker = Worker with { Birth = Today.AddYears(-20), Years = 6, Name = "Анна-Мария О’Коннор" };
        People.Worker(worker, [Skill]);
        Assert.Contains(worker, All<Builder>());
    }

    [Fact]
    public void InvalidName() =>
        Assert.Throws<ArgumentException>(() => People.Worker(Worker with { Name = "Иванов!" }, [Skill]));

    [Fact]
    public void NoSkills() => Assert.Throws<ArgumentException>(() => People.Worker(Worker, []));

    [Fact]
    public void EmptyTeam() => Assert.Throws<ArgumentException>(() => People.Team(All<Brigade>().Single(), []));

    [Fact]
    public void CannotRemoveLeader()
    {
        var team = All<Brigade>().Single();
        var other = All<Builder>().Single(b => b.Id != team.LeaderId);
        Assert.Throws<ArgumentException>(() => People.Team(team, [other.Id]));
        Assert.Contains(All<Member>(), m => m.BuilderId == team.LeaderId);
    }

    [Fact]
    public void DuplicateWorkersAreStoredOnce()
    {
        var team = All<Brigade>().Single();
        People.Team(team, [team.LeaderId, team.LeaderId]);
        Assert.Single(All<Member>());
    }

    [Fact]
    public void FutureWork()
    {
        var report = new WorkReport(Order.SiteId, All<Brigade>().Single().Id, Today.AddDays(1));
        Assert.Throws<ArgumentException>(() => People.Report(report, [new(All<WorkType>().Single().Id, 1)]));
    }
}
