using System.Text;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services.Imports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/imports")]
[Authorize]
public sealed class ImportsController(MaterialCatalogImportService materials, PriceListImportService priceLists) : ControllerBase
{
    [HttpPost("materials")]
    [Authorize(Policy = AppPolicies.MaterialCatalogWrite)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportMaterials(IFormFile? file, [FromQuery] bool dryRun, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await materials.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    [HttpPost("price-lists")]
    [Authorize(Policy = AppPolicies.PriceListWrite)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportPriceLists(IFormFile? file, [FromQuery] bool dryRun, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await priceLists.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    /// <summary>Clientes existentes antes de migrar. Las líneas de crédito importadas quedan pendientes de Dirección.</summary>
    [HttpPost("customers")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportCustomers(
        IFormFile? file, [FromQuery] bool dryRun, [FromServices] Digipac.Services.Commercial.CustomerImportService customers, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await customers.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    /// <summary>Sucursales y almacenes (alta o actualización por Clave), con «Validar» previo.</summary>
    [HttpPost("branches")]
    [Authorize(Policy = AppPolicies.BranchManagement)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportBranches(
        IFormFile? file, [FromQuery] bool dryRun, [FromServices] BranchImportService branches, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await branches.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    /// <summary>Inventario contado de otras sucursales (mercancía e insumos): la diferencia se ajusta en el kárdex.</summary>
    [HttpPost("stock")]
    [Authorize(Roles = AppRoles.IT + "," + AppRoles.Inventory)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportStock(
        IFormFile? file, [FromQuery] bool dryRun, [FromServices] StockImportService stock, [FromServices] IUserScope scope,
        [FromServices] Digipac.Data.AppDbContext db, CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        IReadOnlyCollection<int>? allowed = null;
        if (!current.IsGlobal)
        {
            var own = current.WarehouseId!.Value;
            var main = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
                db.Warehouses.Where(item => item.Id == own).Select(item => item.MainWarehouseId), cancellationToken);
            allowed = main is { } mainId && mainId != own ? [own, mainId] : [own];
        }

        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await stock.ImportAsync(content, file!.FileName, dryRun, allowed, cancellationToken));
    }

    [HttpGet("{kind}/template")]
    public IActionResult Template(string kind, [FromQuery] string? format = null)
    {
        (string Name, Func<string> Csv, Func<byte[]> Xlsx) template = kind switch
        {
            MaterialCatalogImportService.Kind => ("plantilla-materiales", MaterialCatalogImportService.TemplateCsv, MaterialCatalogImportService.TemplateXlsx),
            PriceListImportService.Kind => ("plantilla-listas-de-precios", PriceListImportService.TemplateCsv, PriceListImportService.TemplateXlsx),
            Digipac.Services.Commercial.CustomerImportService.Kind => ("plantilla-clientes", Digipac.Services.Commercial.CustomerImportService.TemplateCsv,
                Digipac.Services.Commercial.CustomerImportService.TemplateXlsx),
            BranchImportService.Kind => ("plantilla-sucursales", BranchImportService.TemplateCsv, BranchImportService.TemplateXlsx),
            StockImportService.Kind => ("plantilla-inventario-sucursales", StockImportService.TemplateCsv, StockImportService.TemplateXlsx),
            _ => throw new NotFoundException($"No existe la plantilla '{kind}'.", "import.unknown_kind"),
        };

        return string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase)
            ? File(Encoding.UTF8.GetBytes(template.Csv()), "text/csv; charset=utf-8", $"{template.Name}.csv")
            : File(template.Xlsx(), XlsxTemplateWriter.ContentType, $"{template.Name}.xlsx");
    }

    /// <summary>El lector de .xlsx necesita un stream con posición.</summary>
    private static async Task<MemoryStream> BufferAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Selecciona un archivo .xlsx o .csv.", "import.file_required");
        }

        if (file.Length > SpreadsheetReader.MaxFileBytes)
        {
            throw new BadRequestException("El archivo excede el tamaño máximo de 10 MB.", "import.file_too_large");
        }

        var memory = new MemoryStream();
        await file.CopyToAsync(memory, cancellationToken);
        memory.Position = 0;
        return memory;
    }
}
