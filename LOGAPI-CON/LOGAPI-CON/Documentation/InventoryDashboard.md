# Dashboard de Inventario

## Flujo

```mermaid
flowchart LR
  UI[Angular InventoryPage] -->|GET /api/inventory/dashboard| API[InventoryController]
  API --> EF[Entity Framework Core]
  EF --> MAT[(MATERIALS)]
  EF --> STK[(WAREHOUSESTOCKS)]
  API --> UI
  UI --> SVG[Gráfica SVG: disponible vs mínimo/máximo]
```

El backend agrega existencias por material y almacén. La disponibilidad se calcula como `QuantityOnHand - QuantityReserved`. Los umbrales provienen de `MATERIALS.MinimumStock`, `ReorderPoint` y `MaximumStock`.

## Contrato API

### `GET /api/inventory/dashboard`

Requiere `Authorization: Bearer {jwt}` y un rol autorizado para Inventario.

Query opcional:

```text
warehouseId=int
```

Respuesta `200`:

```json
{
  "materials": [{
    "materialId": 1,
    "sourceKey": "MAT-001",
    "description": "Material de ejemplo",
    "unitOfMeasure": "PZA",
    "availableQuantity": 18,
    "quantityOnHand": 20,
    "quantityReserved": 2,
    "minimumStock": 10,
    "reorderPoint": 25,
    "maximumStock": 100,
    "averageUnitCost": 80,
    "inventoryValue": 1440,
    "status": "NearMinimum"
  }],
  "totalMaterials": 1,
  "belowMinimum": 0,
  "nearMinimum": 1,
  "aboveMaximum": 0,
  "totalInventoryValue": 1440
}
```

Códigos posibles: `200`, `401`, `403`, `500`.

## Estados

- `BelowMinimum`: disponible menor o igual al mínimo.
- `NearMinimum`: disponible mayor al mínimo y menor o igual al punto de reposición.
- `AboveMaximum`: disponible superior al máximo configurado.
- `Healthy`: dentro de niveles configurados o sin umbrales definidos.

## Base de datos

Ejecutar una vez en la base de datos objetivo:

```text
Database/001_AddMaterialInventoryCore.sql
```

El script es idempotente para las tres tablas nuevas y crea índices para clave de material, grupo, almacén y kardex.

## Verificación

1. Ejecutar la migración SQL.
2. Confirmar que `MATERIALS`, `WAREHOUSESTOCKS` e `INVENTORYMOVEMENTS` existan.
3. Registrar materiales con `MinimumStock`, `ReorderPoint` y `MaximumStock`.
4. Registrar o ajustar existencias mediante `POST /api/inventory/adjustments`.
5. Consultar `GET /api/inventory/dashboard` con un JWT válido.
6. Abrir `/inventory` y confirmar que la pestaña Dashboard muestre KPI, barras, línea amarilla de mínimo y línea verde de máximo.
7. Confirmar que los materiales en estado `BelowMinimum` o `NearMinimum` aparezcan en la lista de atención.
8. Cambiar una existencia y actualizar la pantalla; el valor de disponibilidad y el estado deben cambiar.

## Limitación actual del entorno

La validación TypeScript pasa. La compilación completa de .NET no puede completarse en este equipo mientras falten los analyzers NuGet referenciados por el proyecto. Además, el archivo fuente de los 698 materiales no está presente dentro del workspace; la importación masiva debe ejecutarse cuando se vuelva a colocar el CSV/XLSX en el proyecto.
