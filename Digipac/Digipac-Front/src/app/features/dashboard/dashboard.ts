import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SessionKeeper } from '../../core/services/session-keeper';
import {
  ArrowUpRight,
  ChartColumn,
  Boxes,
  Building2,
  ClipboardList,
  Clock3,
  Contact,
  LifeBuoy,
  ListFilter,
  MessageSquareWarning,
  Landmark,
  LogOut,
  LucideAngularModule,
  LucideIconData,
  MapPinned,
  PackageCheck,
  Receipt,
  Route,
  ShoppingBag,
  ShoppingCart,
  Tags,
  Truck,
  Users,
  Wallet,
  Warehouse,
} from 'lucide-angular';
import { AppModule, canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { environment } from '../../../environments/environment';

type ModuleArea = 'commercial' | 'logistics' | 'supply' | 'admin';

const AREAS: ReadonlyArray<{ id: ModuleArea; title: string }> = [
  { id: 'commercial', title: 'Comercial' },
  { id: 'logistics', title: 'Operación logística' },
  { id: 'supply', title: 'Inventario y abasto' },
  { id: 'admin', title: 'Administración y soporte' },
];

interface DashboardModule {
  area: ModuleArea;
  icon: LucideIconData;
  title: string;
  description: string;
  route: string;
  access: AppModule;
}

export interface DashboardSection {
  title: string;
  offset: number;
  modules: readonly DashboardModule[];
}

/** Posición entre las tarjetas visibles, no un código fijo. */
/** Canal de liberación que se muestra junto a la versión (quitarlo al pasar a la versión estable). */
export const RELEASE_CHANNEL = 'Beta';

/** Rótulo discreto de versión del tablero, p. ej. «v1.0.1 Beta». */
export function versionLabel(version: string | null | undefined, channel: string = RELEASE_CHANNEL): string {
  const clean = (version ?? '').trim().replace(/^v/i, '') || '0.0.0';
  return channel ? `v${clean} ${channel}` : `v${clean}`;
}

export function cardNumber(index: number): string {
  return String(index + 1).padStart(2, '0');
}

export function buildSections(modules: readonly DashboardModule[]): DashboardSection[] {
  const sections: DashboardSection[] = [];
  let offset = 0;
  for (const area of AREAS) {
    const inArea = modules.filter((module) => module.area === area.id);
    if (inArea.length === 0) continue;
    sections.push({ title: area.title, offset, modules: inArea });
    offset += inArea.length;
  }
  return sections;
}

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, LucideAngularModule],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly auth = inject(Auth);
  private readonly sessionKeeper = inject(SessionKeeper);

  readonly session = this.auth.getSession();
  readonly icons = { ArrowUpRight, LogOut };
  protected readonly cardNumber = cardNumber;
  readonly versionLabel = versionLabel(environment.appVersion);

  /** Dentro de cada área, el orden aquí es el orden en pantalla. */
  readonly modules: readonly DashboardModule[] = [
    // ---- Comercial
    {
      area: 'commercial',
      icon: ShoppingCart,
      title: 'Ventas',
      description: 'Cotización → venta → factura CFDI, existencias por almacén e historial de ventas en un solo lugar.',
      route: '/sales',
      access: 'sales',
    },
    {
      area: 'commercial',
      icon: ClipboardList,
      title: 'Órdenes',
      description: 'Tareas pendientes de tu departamento: revisa, resuelve y turna cada pedido.',
      route: '/orders',
      access: 'orders',
    },
    {
      area: 'commercial',
      icon: Tags,
      title: 'Listas de precios',
      description: 'Precios por cliente, sucursal y temporada, escalas por volumen y simulador.',
      route: '/price-lists',
      access: 'priceLists',
    },
    {
      area: 'commercial',
      icon: ChartColumn,
      title: 'Dashboard de ventas',
      description: 'Top de materiales, ventas por día y hora y comparativo por sucursal para prever traspasos.',
      route: '/sales-dashboard',
      access: 'salesDashboard',
    },
    {
      area: 'commercial',
      icon: Contact,
      title: 'Clientes',
      description: 'Catálogo editable, clientes frecuentes (verde) y nuevos (rojo), buró en tiempo real y línea de crédito con autorización de Dirección.',
      route: '/customers',
      access: 'customers',
    },
    {
      area: 'commercial',
      icon: Receipt,
      title: 'Contabilidad y facturación',
      description: 'Monitor fiscal CFDI 4.0, cuentas por cobrar, corte de caja, pólizas y reporte fiscal en PDF/Excel.',
      route: '/accounting',
      access: 'accounting',
    },
    {
      area: 'commercial',
      icon: Wallet,
      title: 'Cuentas por pagar',
      description: 'Facturas de proveedor con XML CFDI, conciliación de 3 vías, programación de pagos y antigüedad de saldos en Excel.',
      route: '/payables',
      access: 'payables',
    },
    {
      area: 'commercial',
      icon: Landmark,
      title: 'Tesorería y gastos',
      description: 'Bancos y cajas con su libro, traspasos y reposición de caja chica; gastos con CFDI o foto, aprobación por monto y pago.',
      route: '/treasury',
      access: 'treasury',
    },
    {
      area: 'commercial',
      icon: ChartColumn,
      title: 'Tablero de Compras y Tesorería',
      description: 'Compras por proveedor, variación de costos, gastos por departamento y cortes con diferencia; exportación a Excel.',
      route: '/purchasing-reports',
      access: 'purchasingReports',
    },
    {
      area: 'commercial',
      icon: Receipt,
      title: 'Caja por turno',
      description: 'Abre tu turno con fondo, registra ingresos y sangrías y cierra con arqueo ciego; Supervisión aprueba diferencias.',
      route: '/cash-register',
      access: 'cashRegister',
    },
    // ---- Operación logística
    {
      area: 'logistics',
      icon: Truck,
      title: 'Vehículos',
      description: 'Flota, capacidad y disponibilidad.',
      route: '/vehicles',
      access: 'vehicles',
    },
    {
      area: 'logistics',
      icon: PackageCheck,
      title: 'Cargas',
      description: 'Asignación manual y orden de paradas.',
      route: '/loads',
      access: 'loads',
    },
    {
      area: 'logistics',
      icon: Route,
      title: 'Rutas',
      description: 'Planificación automática y manual de rutas.',
      route: '/routes',
      access: 'routes',
    },
    {
      area: 'logistics',
      icon: MapPinned,
      title: 'Seguimiento',
      description: 'Consulta del estado operativo de las unidades.',
      route: '/tracking',
      access: 'tracking',
    },
    {
      area: 'logistics',
      icon: ListFilter,
      title: 'Tablero logístico',
      description: 'Pendientes de ruteo, en ruta, entregados e incidencias con filtros por estado en tiempo real.',
      route: '/logistics',
      access: 'logistics',
    },
    // ---- Inventario y abasto
    {
      area: 'supply',
      icon: Boxes,
      title: 'Inventario',
      description: 'Dashboard, catálogo, existencias y alertas de reposición.',
      route: '/inventory',
      access: 'inventory',
    },
    {
      area: 'supply',
      icon: Boxes,
      title: 'Mis insumos',
      description: 'Insumos de los departamentos a tu cargo: faltantes, consumos y resurtido.',
      route: '/my-supplies',
      access: 'mySupplies',
    },
    {
      area: 'supply',
      icon: Warehouse,
      title: 'Almacenes',
      description: 'Alta y edición de almacenes y sucursales: ubicación, coordenadas y estatus.',
      route: '/warehouses',
      access: 'warehouses',
    },
    {
      area: 'supply',
      icon: ShoppingBag,
      title: 'Compras',
      description: 'Órdenes, compromisos y recepción de materiales.',
      route: '/purchases',
      access: 'purchases',
    },
    {
      area: 'supply',
      icon: PackageCheck,
      title: 'Devoluciones y cuarentena',
      description: 'Devoluciones a proveedor con doble autorización y saldo a favor; revisión del material dañado que devuelven los clientes.',
      route: '/supplier-returns',
      access: 'supplierReturns',
    },
    // ---- Administración y soporte
    {
      area: 'admin',
      icon: Building2,
      title: 'Sucursales',
      description: 'Alta y configuración de sucursales (almacén principal, ubicación para ruteo, serie fiscal) y sucursal de trabajo.',
      route: '/branches',
      access: 'branches',
    },
    {
      area: 'admin',
      icon: Users,
      title: 'Usuarios y roles',
      description: 'Administración de usuarios y accesos.',
      route: '/users',
      access: 'users',
    },
    {
      area: 'admin',
      icon: Clock3,
      title: 'Reloj checador',
      description: 'Tu jornada de hoy (entrada, salida, tiempo activo e inactivo); KPIs por área para RH y gerencia, y chequeo de jornada completo para IT y Administración.',
      route: '/time-clock',
      access: 'timeClock',
    },
    {
      area: 'admin',
      icon: MessageSquareWarning,
      title: 'Soporte técnico',
      description: 'Reporta una falla a IT (equipo, sistema, red, accesos o GPS) y sigue el estatus de tus tickets.',
      route: '/support',
      access: 'support',
    },
    {
      area: 'admin',
      icon: LifeBuoy,
      title: 'IT y mesa de ayuda',
      description: 'Tickets de soporte en tablero Kanban y salud en vivo de SignalR, GPS y Google Maps.',
      route: '/it',
      access: 'it',
    },
  ];

  /** Se filtran por rol una sola vez: el rol no cambia sin volver a iniciar sesión. */
  readonly visibleModules: readonly DashboardModule[] = this.modules.filter((module) =>
    canAccess(this.auth.getRole(), module.access),
  );

  readonly sections: readonly DashboardSection[] = buildSections(this.visibleModules);

  /** Cierre limpio: termina la sesión en la API y registra la salida en el reloj checador. */
  logout(): void {
    this.sessionKeeper.signOutNow('Logout');
  }
}
