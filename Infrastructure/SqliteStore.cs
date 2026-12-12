using Construction.Application;
using Construction.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Construction.Infrastructure;

public sealed class SqliteStore : IStore
{
    private readonly string connection;

    public SqliteStore(string path)
    {
        connection = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();
        using var db = new ConstructionContext(connection);
        db.Database.EnsureCreated();
    }

    public T Read<T>(Func<IReadModel, T> query)
    {
        using var db = new ConstructionContext(connection);
        using var tx = db.Database.BeginTransaction();
        var result = query(db);
        tx.Commit();
        return result;
    }

    public void Write(Action<IRepository> command)
    {
        using var db = new ConstructionContext(connection);
        using var tx = db.Database.BeginTransaction();
        command(db);
        db.SaveChanges();
        tx.Commit();
    }
}

internal sealed class ConstructionContext(string connection) : DbContext, IRepository
{
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(connection);

    protected override void OnModelCreating(ModelBuilder model)
    {
        void Link<T, TParent>(string column) where T : Entity where TParent : Entity =>
            model.Entity<T>().HasOne<TParent>().WithMany().HasForeignKey(column).OnDelete(DeleteBehavior.Restrict);

        Link<Estimate, Site>(nameof(Estimate.SiteId));
        Link<Estimate, Material>(nameof(Estimate.MaterialId));
        Link<Delivery, Supplier>(nameof(Delivery.SupplierId));
        Link<Lot, Delivery>(nameof(Lot.DeliveryId));
        Link<Lot, Material>(nameof(Lot.MaterialId));
        Link<Request, Site>(nameof(Request.SiteId));
        Link<RequestLine, Request>(nameof(RequestLine.RequestId));
        Link<RequestLine, Material>(nameof(RequestLine.MaterialId));
        Link<Issue, Request>(nameof(Issue.RequestId));
        Link<Issue, Lot>(nameof(Issue.LotId));
        Link<Qualification, Builder>(nameof(Qualification.BuilderId));
        Link<Qualification, Specialty>(nameof(Qualification.SpecialtyId));
        Link<Brigade, Builder>(nameof(Brigade.LeaderId));
        Link<Member, Brigade>(nameof(Member.BrigadeId));
        Link<Member, Builder>(nameof(Member.BuilderId));
        Link<WorkReport, Site>(nameof(WorkReport.SiteId));
        Link<WorkReport, Brigade>(nameof(WorkReport.BrigadeId));
        Link<WorkLine, WorkReport>(nameof(WorkLine.WorkReportId));
        Link<WorkLine, WorkType>(nameof(WorkLine.WorkTypeId));

        model.Entity<Supplier>().HasIndex(x => x.Inn).IsUnique();
        model.Entity<Member>().HasIndex(x => new { x.BrigadeId, x.BuilderId }).IsUnique();
        model.Entity<Qualification>().HasIndex(x => new { x.BuilderId, x.SpecialtyId }).IsUnique();
        model.Entity<Estimate>().HasIndex(x => new { x.SiteId, x.MaterialId }).IsUnique();
        model.Entity<RequestLine>().HasIndex(x => new { x.RequestId, x.MaterialId }).IsUnique();
        model.Entity<Lot>().HasIndex(x => new { x.DeliveryId, x.MaterialId }).IsUnique();
        model.Entity<WorkLine>().HasIndex(x => new { x.WorkReportId, x.WorkTypeId }).IsUnique();
        model.Entity<Issue>().HasIndex(x => new { x.RequestId, x.LotId }).IsUnique();
    }

    public IReadOnlyList<T> All<T>() where T : Entity => Set<T>().AsNoTracking().ToList();
    public T Get<T>(Guid id) where T : Entity => Set<T>().Find(id)
        ?? throw new InvalidOperationException("Запись не найдена. Обновите список.");

    public void Save<T>(T entity) where T : Entity
    {
        var existing = Set<T>().Find(entity.Id);
        if (existing == null) Set<T>().Add(entity);
        else Entry(existing).CurrentValues.SetValues(entity);
    }

    void IRepository.Remove<T>(T entity) => Set<T>().Remove(entity);
}
