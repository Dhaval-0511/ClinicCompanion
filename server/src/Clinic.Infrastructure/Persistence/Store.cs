using Clinic.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Dapper;
namespace Clinic.Infrastructure;

// Dapper and Identity share the same connection and transaction for each command.
public sealed class Store(AppDbContext db)
{
    public Guid Trace { get; } = Guid.NewGuid();
    private CommandDefinition Command(string sql, object? args, CancellationToken ct) => new(sql, args, db.Database.CurrentTransaction?.GetDbTransaction(), cancellationToken: ct);
    public Task<int> Run(string sql, object? args, CancellationToken ct) => db.Database.GetDbConnection().ExecuteAsync(Command(sql, args, ct));
    public Task<T> One<T>(string sql, object? args, CancellationToken ct) => db.Database.GetDbConnection().QuerySingleAsync<T>(Command(sql, args, ct));
    public Task<T?> Find<T>(string sql, object? args, CancellationToken ct) => db.Database.GetDbConnection().QuerySingleOrDefaultAsync<T>(Command(sql, args, ct));
    public Task<IEnumerable<T>> List<T>(string sql, object? args, CancellationToken ct) => db.Database.GetDbConnection().QueryAsync<T>(Command(sql, args, ct));
    public Task<IDbContextTransaction> Begin(CancellationToken ct) => db.Database.BeginTransactionAsync(ct);
    public Task Audit(Guid? actor, string action, string type, Guid target, CancellationToken ct) => Run("""
      insert into audit.audit_events(actor_id,action,target_type,target_id,correlation_id,outcome)
      values(@actor,@action,@type,@target,@Trace,'Success')
      """, new { actor, action, type, target, Trace }, ct);
}