using System.Text;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services.Imports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>
/// Carga masiva desde .xlsx/.csv con reporte de errores por fila. Con <c>dryRun=true</c> solo valida.
/// Los permisos son los mismos que para editar cada catálogo a mano.
/// </summary>
[ApiController]
[Route("api/imports")]
[Authorize]
public sealed class ImportsController(MaterialCatalogImportService materials, PriceListImportService priceLists) : ControllerBase
{
    private const string PriceListEditors = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT;

    [HttpPost("materials")]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportMaterials(IFormFile? file, [FromQuery] bool dryRun, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await materials.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    [HttpPost("price-lists")]
    [Authorize(Roles = PriceListEditors)]
    [RequestSizeLimit(SpreadsheetReader.MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<ImportReport>> ImportPriceLists(IFormFile? file, [FromQuery] bool dryRun, CancellationToken cancellationToken)
    {
        await using var content = await BufferAsync(file, cancellationToken);
        return Ok(await priceLists.ImportAsync(content, file!.FileName, dryRun, cancellationToken));
    }

    /// <summary>
    /// Plantilla con los encabezados esperados y filas de ejemplo. Por omisión es un Excel (.xlsx) con formato
    /// corporativo y hoja de instrucciones; <c>?format=csv</c> conserva la plantilla CSV anterior.
    /// </summary>
    [HttpGet("{kind}/template")]
    public IActionResult Template(string kind, [FromQuery] string? format = null)
    {
        var name = kind switch
        {
            MaterialCatalogImportService.Kind => "plantilla-materiales",
            PriceListImportService.Kind => "plantilla-listas-de-precios",
            _ => throw new NotFoundException($"No existe la plantilla '{kind}'.", "import.unknown_kind"),
        };

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csv = kind == MaterialCatalogImportService.Kind ? MaterialCatalogImportService.TemplateCsv() : PriceListImportService.TemplateCsv();
            return File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", $"{name}.csv");
        }

        var xlsx = kind == MaterialCatalogImportService.Kind ? MaterialCatalogImportService.TemplateXlsx() : PriceListImportService.TemplateXlsx();
        return File(xlsx, XlsxTemplateWriter.ContentType, $"{name}.xlsx");
    }

    /// <summary>Copia el archivo a memoria (el lector de .xlsx necesita un stream con posición).</summary>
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
