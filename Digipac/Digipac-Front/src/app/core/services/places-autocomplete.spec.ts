import { parseAddressComponents, roundCoordinate } from './places-autocomplete';

describe('parseAddressComponents', () => {
  it('extrae ciudad, estado y CP del formato de Places (New)', () => {
    const parsed = parseAddressComponents([
      { types: ['street_number'], longText: '502' },
      { types: ['locality', 'political'], longText: 'Mérida' },
      { types: ['administrative_area_level_1', 'political'], longText: 'Yucatán', shortText: 'Yuc.' },
      { types: ['postal_code'], longText: '97000' },
    ]);
    expect(parsed).toEqual({ city: 'Mérida', state: 'Yucatán', postalCode: '97000' });
  });

  it('acepta el formato del Geocoder y usa el municipio si no hay localidad', () => {
    const parsed = parseAddressComponents([
      { types: ['administrative_area_level_2', 'political'], long_name: 'Kanasín', short_name: 'Kanasín' },
      { types: ['administrative_area_level_1', 'political'], long_name: 'Yucatán', short_name: 'Yuc.' },
      { types: ['postal_code'], long_name: '97370', short_name: '97370' },
    ]);
    expect(parsed).toEqual({ city: 'Kanasín', state: 'Yucatán', postalCode: '97370' });
  });

  it('descarta códigos postales que no son de 5 dígitos y tolera listas vacías', () => {
    expect(parseAddressComponents([{ types: ['postal_code'], longText: '9700' }]).postalCode).toBeNull();
    expect(parseAddressComponents(undefined)).toEqual({ city: null, state: null, postalCode: null });
  });
});

describe('roundCoordinate', () => {
  it('conserva 8 decimales (≈ 1.1 mm)', () => {
    expect(roundCoordinate(20.967370123456)).toBe(20.96737012);
    expect(roundCoordinate(-89.592586349999)).toBe(-89.59258635);
  });
});
