import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import {
  ArrowUpRight,
  ChartColumn,
  Boxes,
  ClipboardList,
  History,
  LifeBuoy,
  ListFilter,
  MessageSquareWarning,
  LogOut,
  LucideAngularModule,
  LucideIconData,
  MapPinned,
  PackageCheck,
  Route,
  ShoppingBag,
  ShoppingCart,
  Tags,
  Truck,
  Users,
  Warehouse,
} from 'lucide-angular';
import { AppModule, canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';

type ModuleArea = 'commercial' | 'logistics' | 'supply' | 'admin';

/** Secciones del panel en orden de flujo de negocio: vender → entregar → abastecer → administrar. */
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
  /** Módulo de la matriz de acceso que decide si la tarjeta se muestra. */
  access: AppModule;
}

export interface DashboardSection {
  title: string;
  /** Cantidad de tarjetas visibles antes de esta sección: la numeración continúa sin saltos. */
  offset: number;
  modules: readonly DashboardModule[];
}

/** 0 → "01". El número es la posición entre las tarjetas VISIBLES, no un código fijo. */
export function cardNumber(index: number): string {
  return String(index + 1).padStart(2, '0');
}

/** Agrupa por área (en el orden de AREAS) y omite secciones vacías para el rol. */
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
  private readonly router = inject(Router);

  readonly session = this.auth.getSession();
  readonly icons = { ArrowUpRight, LogOut };
  protected readonly cardNumber = cardNumber;

  /** Catálogo de módulos; dentro de cada área, el orden aquí es el orden en pantalla. */
  readonly modules: readonly DashboardModule[] = [
    // ---------------------------------------------------------------- Comercial
    {
      area: 'commercial',
      icon: ShoppingCart,
      title: 'Ventas',
      description: 'Creación de pedidos, validación y evidencias.',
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
      icon: History,
      title: 'Historial de ventas',
      description: 'Ventas finalizadas, búsqueda y paginación.',
      route: '/sales-history',
      access: 'salesHistory',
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
    // ---------------------------------------------------------------- Operación logística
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
    // ---------------------------------------------------------------- Inventario y abasto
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
    // ---------------------------------------------------------------- Administración y soporte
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

  /** Las tarjetas se filtran por rol una sola vez (el rol no cambia sin volver a iniciar sesión). */
  readonly visibleModules: readonly DashboardModule[] = this.modules.filter((module) =>
    canAccess(this.auth.getRole(), module.access),
  );

  readonly sections: readonly DashboardSection[] = buildSections(this.visibleModules);

  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
