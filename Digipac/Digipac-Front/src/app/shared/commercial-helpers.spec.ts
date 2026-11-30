import { cleanValidationMessage } from '../core/errors/app-error';
import { isAllowedForReadOnly } from '../core/interceptors/read-only.interceptor';
import { MATERIAL_CATALOG_WRITE_ROLES, canApproveCredit, canAccess, canWrite } from '../core/security/access';
import { frequencyLabel } from '../core/services/commercial';
import { environment } from '../../environments/environment';
import { cardLastFour, maskCard, stockProblem } from '../features/sales/pages/sales-page/sales-form';
import { spreadOverlappingPins } from './map-pins';
import { needleAngle, riskTone } from './risk-gauge/risk-gauge';

describe('Tacómetro de riesgo', () => {
  it('mapea el score al semicírculo y al semáforo', () => {
    expect(needleAngle(300)).toBe(-90);
    expect(needleAngle(850)).toBe(90);
    expect(needleAngle(575)).toBe(0);
    expect(needleAngle(9999)).toBe(90);
    expect([540, 640, 720].map((score) => riskTone(score, 600))).toEqual(['Red', 'Yellow', 'Green']);
  });
});

describe('Pines del mapa', () => {
  it('separa paradas con la misma coordenada y conserva las que no tienen ubicación', () => {
    const pins = spreadOverlappingPins([{ lat: 20.97, lng: -89.62 }, { lat: 20.97, lng: -89.62 }, null, { lat: 21.0, lng: -89.6 }]);
    const [first, second] = [pins[0]!, pins[1]!];
    expect(first).toEqual({ lat: 20.97, lng: -89.62 });
    expect(second.lat === first.lat && second.lng === first.lng).toBe(false);
    expect(Math.abs(second.lat - 20.97)).toBeLessThan(0.001);
    expect(pins[2]).toBeNull();
    expect(pins[3]).toEqual({ lat: 21.0, lng: -89.6 });
  });
});

describe('Mensajes de validación', () => {
  it('traduce los rangos y requeridos de la API a español', () => {
    expect(cleanValidationMessage('The field Quantity must be between 0.001 and 1000000.')).not.toContain('The field');
    expect(cleanValidationMessage('The field Quantity must be between 0.001 and 1000000.')).toContain('entre');
    expect(cleanValidationMessage('The Customer field is required.')).not.toContain('field is required');
    expect(cleanValidationMessage('La cantidad debe ser mayor que cero.')).toBe('La cantidad debe ser mayor que cero.');
  });
});

describe('Tarjetas y existencias en Ventas', () => {
  it('solo conserva los últimos 4 dígitos', () => {
    expect(cardLastFour('4111 1111 1111 1234')).toBe('1234');
    expect(maskCard('1234')).toBe('************1234');
    expect(cardLastFour('12')).toBeNull();
  });

  it('bloquea reservar más de lo disponible en el almacén seleccionado', () => {
    const line = { materialId: 7, label: 'CEM · Cemento', unitOfMeasure: 'SACO', quantity: 12, unitPrice: 100, taxRate: 16, weightKg: 50,
      fulfillmentAction: 'Reserve' as const, supplierId: null, isPurchasable: true };
    expect(stockProblem([line], { 7: { available: 10 } })).toContain('disponible 10');
    expect(stockProblem([line], { 7: { available: 12 } })).toBeNull();
    expect(stockProblem([{ ...line, fulfillmentAction: 'Transfer' }], { 7: { available: 0 } })).toBeNull();
    expect(stockProblem([line], {})).toBeNull();
  });
});

describe('Gobierno comercial', () => {
  it('Inventario edita el catálogo; Ventas no', () => {
    expect(canWrite('Inventory', MATERIAL_CATALOG_WRITE_ROLES)).toBe(true);
    expect(canWrite('Sales', MATERIAL_CATALOG_WRITE_ROLES)).toBe(false);
    expect(canWrite('Direction', MATERIAL_CATALOG_WRITE_ROLES)).toBe(false);
  });

  it('solo Administración y Dirección autorizan créditos, aunque sean de solo lectura', () => {
    expect(canApproveCredit('Direction')).toBe(true);
    expect(canApproveCredit('Administrator')).toBe(true);
    expect(canApproveCredit('IT')).toBe(false);
    expect(canApproveCredit('Sales')).toBe(false);
    expect(isAllowedForReadOnly('POST', `${environment.apiBaseUrl}/credit-lines/5/approve`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${environment.apiBaseUrl}/credit-lines/5/reject`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${environment.apiBaseUrl}/customer-directory/5/credit-line`)).toBe(false);
  });

  it('el catálogo de clientes es visible para Ventas y Contabilidad, no para Chofer', () => {
    expect(canAccess('Sales', 'customers')).toBe(true);
    expect(canAccess('Accounting', 'customers')).toBe(true);
    expect(canAccess('Direction', 'customers')).toBe(true);
    expect(canAccess('Driver', 'customers')).toBe(false);
    expect(frequencyLabel({ isFrequent: true, classificationSource: 'Manual' })).toBe('Frecuente (manual)');
  });
});
