/// <reference types="google.maps" />
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

declare global {
  interface Window {
    google?: typeof google;
    /** Google lo invoca cuando rechaza la llave (dominio no autorizado, API sin habilitar, facturación…). */
    gm_authFailure?: () => void;
  }
}

/** Mensaje para el usuario cuando Google rechaza la llave del navegador. */
export function mapsAuthFailureMessage(origin: string = typeof location === 'undefined' ? '' : location.origin): string {
  return 'Google Maps rechazó la llave del navegador: este dominio no está autorizado o falta habilitar ' +
    'Maps JavaScript API. En Google Cloud, agrega ' + (origin ? `${origin}/*` : 'este dominio') +
    ' a las restricciones de sitios web de la llave.';
}

@Injectable({
  providedIn: 'root',
})
export class GoogleMapsLoader {
  private readonly apiKey =
    environment.googleMapsApiKey;

  private loadingPromise: Promise<void> | null = null;
  private failed = false;
  private readonly authFailureHandlers = new Set<() => void>();

  /** true si Google rechazó la llave: la API queda desactivada (addListener devuelve undefined). */
  get authFailed(): boolean {
    return this.failed;
  }

  /** Avisa (de inmediato si ya ocurrió) cuando Google rechaza la llave. Devuelve la baja. */
  onAuthFailure(handler: () => void): () => void {
    this.installAuthFailureHook();
    if (this.failed) {
      handler();
      return () => undefined;
    }
    this.authFailureHandlers.add(handler);
    return () => this.authFailureHandlers.delete(handler);
  }

  private installAuthFailureHook(): void {
    if (typeof window === 'undefined' || (window.gm_authFailure as { digipac?: boolean } | undefined)?.digipac) return;
    const previous = window.gm_authFailure;
    const hook = () => {
      this.failed = true;
      previous?.();
      for (const handler of [...this.authFailureHandlers]) handler();
      this.authFailureHandlers.clear();
    };
    (hook as { digipac?: boolean }).digipac = true;
    window.gm_authFailure = hook;
  }

  load(): Promise<void> {
    this.installAuthFailureHook();
    if (window.google?.maps) {
      return Promise.resolve();
    }

    if (this.loadingPromise) {
      return this.loadingPromise;
    }

    this.loadingPromise = new Promise<void>(
      (resolve, reject) => {
        const existingScript =
          document.querySelector(
            'script[data-google-maps]',
          );

        if (existingScript) {
          existingScript.addEventListener(
            'load',
            () => resolve(),
          );

          existingScript.addEventListener(
            'error',
            () => reject(
              new Error(
                'No se pudo cargar Google Maps.',
              ),
            ),
          );

          return;
        }

        const script = document.createElement('script');

        script.dataset['googleMaps'] = 'true';
        script.async = true;
        script.defer = true;
        script.src = 'https://maps.googleapis.com/maps/api/js' + `?key=${this.apiKey}` +
          '&v=weekly' + '&libraries=geometry,marker';

        script.onload = () => resolve();

        script.onerror = () => reject(
          new Error(
            'No se pudo cargar Google Maps.',
          ),
        );

        document.head.appendChild(script);
      });
    return this.loadingPromise;
  }

  addMarker(
    map: google.maps.Map,
    position: google.maps.LatLngLiteral,
    title?: string): google.maps.Marker {
    return new google.maps.Marker({
      position,
      map,
      title: title || '',
    });
  }

  async addAdvancedMarker(
    map: google.maps.Map,
    position: google.maps.LatLngLiteral,
    title?: string
  ): Promise<google.maps.marker.AdvancedMarkerElement> {
    const { AdvancedMarkerElement } = (await google.maps.importLibrary(
      'marker'
    )) as google.maps.MarkerLibrary;

    return new AdvancedMarkerElement({
      map,
      position,
      title: title || '',
    });
  }
}
