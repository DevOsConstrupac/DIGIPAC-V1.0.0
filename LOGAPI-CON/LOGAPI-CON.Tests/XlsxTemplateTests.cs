using System.IO.Compression;
using System.Xml.Linq;
using LOGAPI_CON.Services.Imports;

namespace LOGAPI_CON.Tests;

/// <summary>
/// Las plantillas .xlsx con formato deben seguir siendo legibles por el importador sin cambiar su lógica:
/// la hoja «Datos» es la primera y su fila 1 son exactamente los encabezados de <c>Columns</c>.
/// </summary>
public sealed class XlsxTemplateTests
{
    [Fact]
    public void Material_template_round_trips_through_the_reader_with_the_same_headers()
    {
        var table = SpreadsheetReader.Read(new MemoryStream(MaterialCatalogImportService.TemplateXlsx()), "plantilla-materiales.xlsx");

        Assert.Equal(
            MaterialCatalogImportService.Columns.Select(column => SpreadsheetReader.NormalizeHeader(column.Header)),
            table.Headers);
        foreach (var column in MaterialCatalogImportService.Columns)
        {
            Assert.True(table.Column(column.Aliases) >= 0, $"La columna {column.Header} no se reconoce.");
        }

        var sample = Assert.Single(table.Rows);
        Assert.Equal(2, sample.RowNumber);
        Assert.Equal("CEM-50", sample.Cells[table.Column("clave")]);
        Assert.Equal("185.50", sample.Cells[table.Column("costo")]);
    }

    [Fact]
    public void Price_list_template_round_trips_with_both_volume_tiers()
    {
        var table = SpreadsheetReader.Read(new MemoryStream(PriceListImportService.TemplateXlsx()), "plantilla-listas-de-precios.xlsx");

        Assert.Equal(
            PriceListImportService.Columns.Select(column => SpreadsheetReader.NormalizeHeader(column.Header)),
            table.Headers);
        Assert.Equal(["1", "100"], table.Rows.Select(row => row.Cells[table.Column("cantidadminima")]));
    }

    [Fact]
    public void Template_is_styled_and_keeps_the_guide_out_of_the_imported_sheet()
    {
        using var zip = new ZipArchive(new MemoryStream(MaterialCatalogImportService.TemplateXlsx()));
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        var workbook = XDocument.Load(zip.GetEntry("xl/workbook.xml")!.Open());
        Assert.Equal(["Datos", "Instrucciones"], workbook.Descendants(ns + "sheet").Select(sheet => (string)sheet.Attribute("name")!));

        var data = XDocument.Load(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        Assert.NotNull(data.Descendants(ns + "pane").SingleOrDefault(pane => (string?)pane.Attribute("state") == "frozen"));
        Assert.NotEmpty(data.Descendants(ns + "dataValidation"));
        Assert.All(data.Descendants(ns + "row").First().Elements(ns + "c"), cell => Assert.NotNull(cell.Attribute("s")));

        var styles = XDocument.Load(zip.GetEntry("xl/styles.xml")!.Open());
        Assert.Contains(styles.Descendants(ns + "fgColor"), color => (string?)color.Attribute("rgb") == "FF0272EA");
    }

    [Fact]
    public void Csv_templates_keep_their_previous_content()
    {
        Assert.Equal(
            "﻿Clave,Descripcion,Grupo,Unidad,NumeroParte,Marca,CodigoBarras,Moneda,Costo,PrecioSugerido,IVA,ClaveSAT,PesoKg,Minimo,PuntoReposicion,Maximo,Comprable,Vendible,Servicio\r\n" +
            "CEM-50,Cemento gris 50 kg,Cementos,BULTO,CPC-30R,Cemex,7501234567890,MXN,185.50,229.00,16,30111601,50,20,40,200,Si,Si,No\r\n",
            MaterialCatalogImportService.TemplateCsv());
        Assert.Equal(
            "﻿ListaClave,ListaNombre,Moneda,ClaveMaterial,Precio,CantidadMinima\r\n" +
            "MAYOREO,Lista de mayoreo,MXN,CEM-50,219.00,1\r\nMAYOREO,Lista de mayoreo,MXN,CEM-50,205.50,100\r\n",
            PriceListImportService.TemplateCsv());
    }
}
