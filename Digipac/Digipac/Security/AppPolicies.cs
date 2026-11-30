using Microsoft.AspNetCore.Authorization;

namespace Digipac.Security
{
    /// <summary>Fuente única del backend; el frontend replica las listas en core/security/access.ts.</summary>
    public static class AppPolicies
    {
        public const string CanPlanRoutes = "CanPlanRoutes";

        public const string ItSupport = "ItSupport";

        public const string ItSupportManage = "ItSupportManage";

        public const string CanManageUsers = "CanManageUsers";

        public const string CanCreateUsers = "CanCreateUsers";

        public const string CanChangeUserRoles = "CanChangeUserRoles";

        public const string CanChangeUserStatus = "CanChangeUserStatus";

        public const string CanResetPasswords = "CanResetPasswords";

        public const string SalesModule = "SalesModule";

        public const string SalesHistory = "SalesHistory";

        public const string InventoryRead = "InventoryRead";

        public const string InventoryWrite = "InventoryWrite";

        /// <summary>Operar el apartado físico (separar, listo para revisión, conteo, reubicar): IT, Inventario y Almacén.</summary>
        public const string MaterialHoldsWrite = "MaterialHoldsWrite";

        public const string MaterialCatalogRead = "MaterialCatalogRead";

        public const string LogisticsBoard = "LogisticsBoard";

        public const string WorkflowBulkActions = "WorkflowBulkActions";

        public const string PurchasingModule = "PurchasingModule";

        public const string PriceListRead = "PriceListRead";

        public const string PriceListWrite = "PriceListWrite";

        /// <summary>Consulta del módulo contable (monitor fiscal, CxC, cortes, pólizas, reportes).</summary>
        public const string AccountingModule = "AccountingModule";

        /// <summary>Timbrar, cancelar, cerrar cortes y editar perfiles fiscales.</summary>
        public const string AccountingWrite = "AccountingWrite";

        /// <summary>Evaluación de buró: la inicia el vendedor o Contabilidad.</summary>
        public const string CreditEvaluation = "CreditEvaluation";

        /// <summary>Registrar abonos en cuentas por cobrar.</summary>
        public const string ReceivablesWrite = "ReceivablesWrite";

        /// <summary>Consulta de CFDI (XML/PDF), tickets, clientes fiscales y cartera: Ventas los entrega al cliente.</summary>
        public const string FiscalDocuments = "FiscalDocuments";

        /// <summary>Alta, edición, baja masiva e importación del catálogo de materiales (IT e Inventario).</summary>
        public const string MaterialCatalogWrite = "MaterialCatalogWrite";

        /// <summary>Reporte de auditoría de existencias (incluye costos).</summary>
        public const string InventoryAudit = "InventoryAudit";

        public const string OfficeSuppliesRead = "OfficeSuppliesRead";
        public const string OfficeSuppliesWrite = "OfficeSuppliesWrite";

        /// <summary>Catálogo de clientes, clasificación y reporte de buró.</summary>
        public const string CustomersRead = "CustomersRead";
        public const string CustomersWrite = "CustomersWrite";

        /// <summary>Autorizar líneas de crédito editadas a mano: dueño de la empresa (Dirección) o Administración.</summary>
        public const string CreditLineApproval = "CreditLineApproval";

        /// <summary>Módulo de sucursales: alta, configuración y cambio de contexto. IT, Administración y Dirección.</summary>
        public const string BranchManagement = "BranchManagement";

        /// <summary>Devoluciones, notas de crédito y reembolsos de ventas.</summary>
        public const string SalesReturns = "SalesReturns";

        /// <summary>Cuentas por pagar: facturas de proveedor, pagos, antigüedad y recepciones por facturar (consulta).</summary>
        public const string PayablesRead = "PayablesRead";

        /// <summary>Registrar facturas de proveedor y pagos, y cancelarlos.</summary>
        public const string PayablesWrite = "PayablesWrite";

        /// <summary>Autorizar facturas de excepción (captura manual o diferencia del match de tres vías): Dirección o Administración.</summary>
        public const string PayablesApproval = "PayablesApproval";

        /// <summary>Tesorería: cuentas, libro de movimientos y saldos (consulta).</summary>
        public const string TreasuryRead = "TreasuryRead";

        /// <summary>Alta de cuentas, depósitos/retiros manuales, traspasos, reposición de caja chica y reversas.</summary>
        public const string TreasuryWrite = "TreasuryWrite";

        /// <summary>Consulta de gastos (Supervisor también, porque aprueba hasta el umbral).</summary>
        public const string ExpensesRead = "ExpensesRead";

        /// <summary>Capturar, enviar, pagar y cancelar gastos. Aprobar lo decide ExpenseService (gerente, Supervisor o Dirección).</summary>
        public const string ExpensesWrite = "ExpensesWrite";

        /// <summary>Caja por turno: consultar turnos (el cajero solo los suyos; lo filtra CashShiftService).</summary>
        public const string CashShiftRead = "CashShiftRead";

        /// <summary>Abrir el turno propio, registrar ingresos/retiros y hacer el arqueo.</summary>
        public const string CashShiftOperate = "CashShiftOperate";

        /// <summary>Devoluciones a proveedor y cuarentena (consulta).</summary>
        public const string SupplierReturnsRead = "SupplierReturnsRead";

        /// <summary>Capturar devoluciones a proveedor (autorizar y aplicar el saldo lo valida SupplierReturnService).</summary>
        public const string SupplierReturnsWrite = "SupplierReturnsWrite";

        /// <summary>Revisar el material en cuarentena (regresar a existencia, dar de baja o devolver al proveedor).</summary>
        public const string QuarantineWrite = "QuarantineWrite";

        /// <summary>
        /// Tablero y reportes de Compras y Tesorería. Compras ve compras por proveedor y variación de costos; el bloque de
        /// tesorería, gastos y cortes de caja exige además ExpensesRead (Contabilidad, Supervisión y dirección).
        /// </summary>
        public const string PurchasingReports = "PurchasingReports";

        /// <summary>
        /// Reporte del reloj checador (tiempo activo vs inactivo de otros usuarios): IT, Administración y Dirección ven todas
        /// las sucursales; Supervisión solo la suya (UserScope). Cada usuario ve lo propio en api/time-clock/me sin esta política.
        /// </summary>
        public const string TimeClockReports = "TimeClockReports";

        public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
        {
            [ItSupport] = [AppRoles.IT, AppRoles.Administrator],
            [ItSupportManage] = [.. AppRoles.FullControl],
            [CanPlanRoutes] = [.. AppRoles.FullControl, AppRoles.Supervisor, AppRoles.Logistics],
            [CanManageUsers] = [AppRoles.IT, AppRoles.Administrator],
            [CanCreateUsers] = [.. AppRoles.FullControl],
            [CanChangeUserRoles] = [.. AppRoles.FullControl],
            [CanChangeUserStatus] = [.. AppRoles.FullControl],
            [CanResetPasswords] = [.. AppRoles.FullControl],
            [SalesModule] = [.. AppRoles.Oversight, AppRoles.Sales],
            [SalesHistory] = [.. AppRoles.Oversight, AppRoles.Sales],
            [InventoryRead] = [.. AppRoles.Oversight, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse, AppRoles.Sales],
            [InventoryWrite] = [.. AppRoles.FullControl],
            [MaterialHoldsWrite] = [.. AppRoles.FullControl, AppRoles.Inventory, AppRoles.Warehouse],
            [MaterialCatalogRead] = [.. AppRoles.Oversight, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse, AppRoles.Sales],
            [LogisticsBoard] = [.. AppRoles.Oversight, AppRoles.Logistics, AppRoles.Supervisor, AppRoles.Inventory, AppRoles.Warehouse],
            [WorkflowBulkActions] = [.. AppRoles.FullControl],
            [PurchasingModule] = [.. AppRoles.Oversight, AppRoles.Purchasing, AppRoles.Inventory, AppRoles.Warehouse],
            [PriceListRead] = [.. AppRoles.Oversight, AppRoles.Sales],
            [PriceListWrite] = [.. AppRoles.FullControl],
            [AccountingModule] = [.. AppRoles.Oversight, AppRoles.Accounting],
            [AccountingWrite] = [.. AppRoles.FullControl, AppRoles.Accounting],
            [CreditEvaluation] = [.. AppRoles.Oversight, AppRoles.Sales, AppRoles.Accounting],
            [ReceivablesWrite] = [.. AppRoles.FullControl, AppRoles.Accounting, AppRoles.Sales],
            [FiscalDocuments] = [.. AppRoles.Oversight, AppRoles.Sales, AppRoles.Accounting],
            [MaterialCatalogWrite] = [.. AppRoles.FullControl, AppRoles.Inventory],
            [InventoryAudit] = [.. AppRoles.Oversight, AppRoles.Inventory],
            [OfficeSuppliesRead] = [.. AppRoles.Oversight, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse],
            [OfficeSuppliesWrite] = [.. AppRoles.FullControl, AppRoles.Inventory, AppRoles.Purchasing],
            [CustomersRead] = [.. AppRoles.Oversight, AppRoles.Sales, AppRoles.Accounting, AppRoles.Logistics, AppRoles.Purchasing],
            [CustomersWrite] = [.. AppRoles.FullControl, AppRoles.Sales, AppRoles.Accounting],
            [CreditLineApproval] = [AppRoles.Administrator, AppRoles.Direction],
            [BranchManagement] = [.. AppRoles.Oversight],
            [SalesReturns] = [.. AppRoles.FullControl, AppRoles.Sales, AppRoles.Accounting],
            [PayablesRead] = [.. AppRoles.Oversight, AppRoles.Accounting, AppRoles.Purchasing],
            [PayablesWrite] = [.. AppRoles.FullControl, AppRoles.Accounting],
            [PayablesApproval] = [AppRoles.Administrator, AppRoles.Direction],
            [TreasuryRead] = [.. AppRoles.Oversight, AppRoles.Accounting],
            [TreasuryWrite] = [.. AppRoles.FullControl, AppRoles.Accounting],
            [ExpensesRead] = [.. AppRoles.Oversight, AppRoles.Accounting, AppRoles.Supervisor],
            [ExpensesWrite] = [.. AppRoles.FullControl, AppRoles.Accounting],
            [CashShiftRead] = [.. AppRoles.Oversight, AppRoles.Supervisor, AppRoles.Accounting, AppRoles.Sales],
            [CashShiftOperate] = [.. AppRoles.FullControl, AppRoles.Sales, AppRoles.Accounting, AppRoles.Supervisor],
            [SupplierReturnsRead] = [.. AppRoles.Oversight, AppRoles.Purchasing, AppRoles.Inventory, AppRoles.Warehouse, AppRoles.Accounting, AppRoles.Supervisor],
            [SupplierReturnsWrite] = [.. AppRoles.FullControl, AppRoles.Purchasing, AppRoles.Inventory, AppRoles.Warehouse],
            [QuarantineWrite] = [.. AppRoles.FullControl, AppRoles.Inventory, AppRoles.Warehouse],
            [PurchasingReports] = [.. AppRoles.Oversight, AppRoles.Accounting, AppRoles.Purchasing, AppRoles.Supervisor],
            // Chequeo de jornada completo (detalle, periodos, sesiones, Excel). Los KPIs por área los resuelve TimeClockInsightsService.
            [TimeClockReports] = [AppRoles.IT, AppRoles.Administrator],
        };

        public static void Configure(AuthorizationOptions options)
        {
            foreach (var (name, roles) in Roles)
            {
                options.AddPolicy(name, policy => policy.RequireRole(roles));
            }
        }
    }
}
