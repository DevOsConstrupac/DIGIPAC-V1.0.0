using Microsoft.EntityFrameworkCore;

namespace Digipac.Data;

public static class MaterialCatalogSeed
{
    public static async Task ApplyAsync(AppDbContext db, string materialsImportPath, CancellationToken cancellationToken = default)
    {
        if (await db.Materials.AnyAsync(cancellationToken) || !File.Exists(materialsImportPath))
        {
            return;
        }

        var importSql = await File.ReadAllTextAsync(materialsImportPath, cancellationToken);
        await db.Database.ExecuteSqlRawAsync(importSql, cancellationToken);
    }
}
