using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Data;

/// <summary>
/// Carga inicial del catálogo de materiales (Database/002_ImportMaterials.sql) cuando la tabla está vacía.
/// <para>
/// Ya no crea esquema: las tablas, índices y llaves de inventario las administran las migraciones de EF
/// (ver la línea base <c>SyncModelSnapshot</c>). Así el snapshot y la base coinciden y
/// <c>dotnet ef migrations add</c> vuelve a generar solo los cambios reales del modelo.
/// </para>
/// </summary>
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
