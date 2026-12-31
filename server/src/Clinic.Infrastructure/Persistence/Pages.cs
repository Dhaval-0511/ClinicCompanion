using Clinic.Application;
using Dapper;
namespace Clinic.Infrastructure;

public static class Pages
{
    // Only service-owned projections and whitelisted order expressions enter the SQL.
    public static async Task<Paged> Read(this Store db, string query, object? values, Page page, CancellationToken ct, string defaultOrder = "name", string[]? allowed = null)
    {
        var filter = page.Sort?.Split(':') ?? [defaultOrder];
        Fault.Check((allowed ?? [defaultOrder]).Contains(filter[0]) && filter.Length <= 2 && (filter.Length == 1 || filter[1] is "asc" or "desc"), "Invalid sort");
        var direction = filter.Length == 2 && filter[1] == "desc" ? "desc" : "asc";
        var args = new DynamicParameters(values);
        args.Add("skip", page.Offset);
        args.Add("take", page.PageSize);
        args.Add("q", "%" + page.Search?.Trim() + "%");
        var count = await db.One<long>($"select count(*) from ({query}) rows_count", args, ct);
        var items = await db.List<dynamic>($"{query} order by \"{filter[0]}\" {direction}, id limit @take offset @skip", args, ct);
        return new(items, page.PageNumber, page.PageSize, count);
    }
}