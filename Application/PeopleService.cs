using static Construction.Application.Rules;
namespace Construction.Application;

public sealed class PeopleService(IStore store, TimeProvider clock)
{
    public void Worker(Builder person, IReadOnlyCollection<Guid> skills) => store.Write(db =>
    {
        Text(person.Name, person.Address);
        Require(person.Gender is "М" or "Ж", "Выберите пол.");
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        Require(person.Years >= 0 && person.Years <= today.Year - 1 &&
            person.Birth < today && person.Birth <= today.AddYears(-person.Years), "Проверьте стаж и дату рождения.");
        Require(skills.Count > 0, "Укажите специальности.");
        foreach (var id in skills) db.Get<Specialty>(id);
        db.Save(person);
        Links(db, db.All<Qualification>().Where(x => x.BuilderId == person.Id),
            skills.Distinct().Select(id => new Qualification(person.Id, id)), x => x.SpecialtyId);
    });

    public void Team(Brigade team, IReadOnlyCollection<Guid> workers) => store.Write(db =>
    {
        Text(team.Name);
        Require(workers.Contains(team.LeaderId), "Отметьте бригадира в составе бригады.");
        foreach (var id in workers) db.Get<Builder>(id);
        db.Save(team);
        Links(db, db.All<Member>().Where(x => x.BrigadeId == team.Id),
            workers.Distinct().Select(id => new Member(team.Id, id)), x => x.BuilderId);
    });

    public void Report(WorkReport report, IReadOnlyList<Position> rows) => store.Write(db =>
    {
        db.Get<Site>(report.SiteId);
        db.Get<Brigade>(report.BrigadeId);
        Positions<WorkType>(db, rows);
        Require(!db.All<WorkReport>().Any(x => x.Id == report.Id), "Документ уже зарегистрирован.");
        db.Save(report);
        foreach (var row in rows) db.Save(new WorkLine(report.Id, row.ItemId, row.Amount));
    });
}
