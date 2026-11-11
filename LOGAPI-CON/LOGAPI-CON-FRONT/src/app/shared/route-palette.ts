/// <reference types="google.maps" />

/**
 * Paleta y pines de ruta compartidos por todos los mapas (seguimiento, ruteo y mapa del pedido).
 * Cada carga/camión recibe un color estable (derivado de su id) para que el trazo, los pines de sus
 * paradas y el marcador de la unidad coincidan en cualquier pantalla.
 */
export const ROUTE_COLORS: readonly string[] = [
  '#0272ea', // azul de la marca
  '#db2777', // magenta
  '#059669', // verde
  '#ea580c', // naranja
  '#7c3aed', // violeta
  '#0891b2', // cian
  '#ca8a04', // ocre
  '#dc2626', // rojo
  '#4f46e5', // índigo
  '#65a30d', // lima
];

/** Color estable para una carga (o unidad cuando aún no hay carga). */
export function routeColor(key: number | null | undefined): string {
  const index = Math.abs(Number(key ?? 0)) % ROUTE_COLORS.length;
  return ROUTE_COLORS[index];
}

export const CLOSED_STOP_COLOR = '#867d77';
/** Almacenes de salida (S) y retorno (R): azul secundario de la marca, distinto de cualquier ruta. */
export const WAREHOUSE_PIN_COLOR = '#01397c';
export const STALE_VEHICLE_COLOR = '#9ca3af';

function svgUrl(svg: string): string {
  return `data:image/svg+xml;charset=UTF-8,${encodeURIComponent(svg)}`;
}

/**
 * Pin corporativo de parada: gota esbelta con aro blanco, sombra suave proyectada y disco interior donde va el
 * número. El contorno oscuro al 18 % separa el pin de cualquier fondo (calles claras, satélite o modo oscuro).
 */
export function stopPinIcon(color: string, options: { highlighted?: boolean } = {}): google.maps.Icon {
  const highlighted = !!options.highlighted;
  const size = highlighted ? 38 : 30;
  const ring = highlighted ? '#1f1c18' : '#faf7f2';
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" width="32" height="44" viewBox="0 0 32 44">` +
    `<defs><filter id="s" x="-30%" y="-20%" width="160%" height="150%">` +
    `<feDropShadow dx="0" dy="1.5" stdDeviation="1.4" flood-color="#0f172a" flood-opacity="0.32"/></filter></defs>` +
    `<ellipse cx="16" cy="41.5" rx="5" ry="1.6" fill="#0f172a" opacity="0.18"/>` +
    `<path filter="url(#s)" d="M16 2.5C8.8 2.5 3 8.2 3 15.3c0 9.4 11.3 22.2 12.2 23.2a1.1 1.1 0 0 0 1.6 0C17.7 37.5 29 24.7 29 15.3 29 8.2 23.2 2.5 16 2.5z" ` +
    `fill="${color}" stroke="${ring}" stroke-width="2.2"/>` +
    `<circle cx="16" cy="15.2" r="8.6" fill="#0f172a" fill-opacity="0.16"/></svg>`;

  return {
    url: svgUrl(svg),
    scaledSize: new google.maps.Size(size, size * 1.375),
    anchor: new google.maps.Point(size / 2, size * 1.31),
    labelOrigin: new google.maps.Point(size / 2, size * 0.475),
  };
}

/** Pin cuadrado redondeado para almacenes (S = salida, R = retorno), con la misma sombra que las paradas. */
export function warehousePinIcon(color: string): google.maps.Icon {
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" width="32" height="34" viewBox="0 0 32 34">` +
    `<defs><filter id="s" x="-30%" y="-30%" width="160%" height="160%">` +
    `<feDropShadow dx="0" dy="1.5" stdDeviation="1.4" flood-color="#0f172a" flood-opacity="0.32"/></filter></defs>` +
    `<rect filter="url(#s)" x="3" y="2.5" width="26" height="26" rx="8" fill="${color}" stroke="#faf7f2" stroke-width="2.2"/></svg>`;

  return {
    url: svgUrl(svg),
    scaledSize: new google.maps.Size(30, 32),
    anchor: new google.maps.Point(15, 15),
    labelOrigin: new google.maps.Point(15, 14.5),
  };
}

/** Etiqueta blanca para pines numerados. */
export function pinLabel(text: string): google.maps.MarkerLabel {
  return {
    text,
    color: '#faf7f2',
    fontSize: text.length > 2 ? '10px' : '12px',
    fontWeight: '600',
    fontFamily: "'Inter', 'Segoe UI', sans-serif",
  };
}

/**
 * Silueta de camión vista desde arriba (cabina adelante + caja), con el color de su ruta (gris si la lectura
 * GPS es antigua). Es inconfundible frente a los pines de gota (paradas) y los cuadrados S/R (almacenes).
 * La cabina apunta al rumbo del GPS; el ancla está en el centro para que gire sobre su posición real.
 */
export const VEHICLE_ARROW_PATH =
  'M -5 -14 L 5 -14 Q 7 -14 7 -12 L 7 -6 L -7 -6 L -7 -12 Q -7 -14 -5 -14 Z ' +
  'M -7.5 -4.5 L 7.5 -4.5 L 7.5 13 Q 7.5 14 6.5 14 L -6.5 14 Q -7.5 14 -7.5 13 Z';

export function vehicleIcon(color: string, heading: number | null | undefined, stale: boolean): google.maps.Symbol {
  return {
    path: VEHICLE_ARROW_PATH,
    scale: 1.05,
    rotation: Number(heading ?? 0),
    anchor: new google.maps.Point(0, 0),
    fillColor: stale ? STALE_VEHICLE_COLOR : color,
    fillOpacity: 1,
    strokeColor: '#faf7f2',
    strokeWeight: 2.2,
  };
}

/** Trazo de la ruta con su color. */
export function routeStroke(color: string): google.maps.PolylineOptions {
  return { strokeColor: color, strokeOpacity: 0.9, strokeWeight: 5, zIndex: 10 };
}

/** Contorno blanco bajo el trazo para separarlo de las calles. */
export function routeHalo(): google.maps.PolylineOptions {
  return { strokeColor: '#faf7f2', strokeOpacity: 0.9, strokeWeight: 9, zIndex: 9 };
}

/**
 * Capa de flujo sobre la ruta: chevrones blancos translúcidos que avanzan en el sentido del recorrido
 * (los anima `MapMotion.flow`). Sin trazo propio: solo los íconos.
 */
export function routeFlow(): google.maps.PolylineOptions {
  return {
    strokeOpacity: 0,
    zIndex: 11,
    clickable: false,
    icons: [{
      icon: {
        path: 'M -2.2 1.4 L 0 -1.2 L 2.2 1.4',
        strokeColor: '#faf7f2',
        strokeOpacity: 0.85,
        strokeWeight: 1.8,
        scale: 1.6,
      },
      offset: '0px',
      repeat: '34px',
    }],
  };
}
