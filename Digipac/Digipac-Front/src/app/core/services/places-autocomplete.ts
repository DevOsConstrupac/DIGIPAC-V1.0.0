/// <reference types="google.maps" />
import { Injectable, inject } from '@angular/core';
import { GoogleMapsLoader } from './google-maps-loader';

export interface ResolvedAddress {
  address: string;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  /** WGS84 a 8 decimales (≈ 1.1 mm). */
  latitude: number;
  longitude: number;
}

export interface AddressSuggestion {
  id: string;
  main: string;
  secondary: string;
  /** Places (New): se resuelve con Place.fetchFields. */
  prediction?: google.maps.places.PlacePrediction;
  /** Respaldo con Geocoding: la sugerencia ya trae todo resuelto. */
  resolved?: ResolvedAddress;
}

export interface AddressComponentLike {
  types: readonly string[];
  longText?: string | null;
  shortText?: string | null;
  long_name?: string;
  short_name?: string;
}

const COORDINATE_DECIMALS = 8;

export function roundCoordinate(value: number): number {
  const factor = 10 ** COORDINATE_DECIMALS;
  return Math.round(value * factor) / factor;
}

export function parseAddressComponents(components: readonly AddressComponentLike[] | null | undefined): {
  city: string | null;
  state: string | null;
  postalCode: string | null;
} {
  const list = components ?? [];
  const pick = (...types: string[]): string | null => {
    for (const type of types) {
      const match = list.find((item) => item.types.includes(type));
      const text = match?.longText ?? match?.long_name ?? null;
      if (text?.trim()) return text.trim();
    }
    return null;
  };

  const postal = pick('postal_code');
  return {
    city: pick('locality', 'administrative_area_level_2', 'sublocality', 'sublocality_level_1'),
    state: pick('administrative_area_level_1'),
    postalCode: postal && /^\d{5}$/.test(postal) ? postal : null,
  };
}

/** Places API (New) con respaldo en Geocoding. */
@Injectable({ providedIn: 'root' })
export class PlacesAutocompleteService {
  private readonly loader = inject(GoogleMapsLoader);
  private sessionToken: google.maps.places.AutocompleteSessionToken | null = null;
  /** Se desactiva Places tras el primer error de permisos para no reintentar en cada tecla. */
  private placesAvailable = true;

  async suggest(input: string): Promise<AddressSuggestion[]> {
    const text = input.trim();
    if (text.length < 3) return [];
    await this.loader.load();

    if (this.placesAvailable) {
      try {
        const places = (await google.maps.importLibrary('places')) as google.maps.PlacesLibrary;
        this.sessionToken ??= new places.AutocompleteSessionToken();
        const { suggestions } = await places.AutocompleteSuggestion.fetchAutocompleteSuggestions({
          input: text,
          sessionToken: this.sessionToken,
          includedRegionCodes: ['mx'],
          language: 'es',
          region: 'mx',
        });
        return suggestions
          .map((item) => item.placePrediction)
          .filter((prediction): prediction is google.maps.places.PlacePrediction => !!prediction)
          .slice(0, 6)
          .map((prediction) => ({
            id: prediction.placeId,
            main: prediction.mainText?.text ?? prediction.text.text,
            secondary: prediction.secondaryText?.text ?? '',
            prediction,
          }));
      } catch {
        this.placesAvailable = false;
      }
    }

    return this.geocodeSuggestions(text);
  }

  async resolve(suggestion: AddressSuggestion): Promise<ResolvedAddress> {
    if (suggestion.resolved) return suggestion.resolved;
    if (!suggestion.prediction) throw new Error('Sugerencia sin datos de ubicación.');

    const place = suggestion.prediction.toPlace();
    await place.fetchFields({ fields: ['formattedAddress', 'addressComponents', 'location'] });
    // El token se consume al resolver: la siguiente búsqueda abre una sesión nueva.
    this.sessionToken = null;

    const location = place.location;
    if (!location) throw new Error('Google no devolvió coordenadas para esta dirección.');

    return {
      address: place.formattedAddress ?? `${suggestion.main}, ${suggestion.secondary}`,
      ...parseAddressComponents(place.addressComponents as AddressComponentLike[] | undefined),
      latitude: roundCoordinate(location.lat()),
      longitude: roundCoordinate(location.lng()),
    };
  }

  private async geocodeSuggestions(text: string): Promise<AddressSuggestion[]> {
    const geocoder = new google.maps.Geocoder();
    try {
      const { results } = await geocoder.geocode({ address: text, region: 'mx', language: 'es' });
      return results.slice(0, 6).map((result) => {
        const [main, ...rest] = result.formatted_address.split(',');
        return {
          id: result.place_id,
          main: main.trim(),
          secondary: rest.join(',').trim(),
          resolved: {
            address: result.formatted_address,
            ...parseAddressComponents(result.address_components),
            latitude: roundCoordinate(result.geometry.location.lat()),
            longitude: roundCoordinate(result.geometry.location.lng()),
          },
        };
      });
    } catch {
      return [];
    }
  }
}
