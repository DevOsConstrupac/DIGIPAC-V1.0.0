import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../../environments/environment';
import { DeliveryEvidenceService } from './delivery-evidence';

const endpoint = `${environment.apiBaseUrl}/orders`;

describe('DeliveryEvidenceService · evidencia fotográfica (Etapa 3)', () => {
  let http: HttpTestingController;
  let service: DeliveryEvidenceService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    service = TestBed.inject(DeliveryEvidenceService);
  });

  afterEach(() => http.verify());

  const photo = () => new File([new Uint8Array([0xff, 0xd8, 0xff, 0xe0])], 'entrega.jpg', { type: 'image/jpeg' });

  it('sends the photo type, device position, accuracy and capture time', () => {
    service.upload(7, photo(), 'Material en sitio', 'Facade', {
      latitude: 21.0254, longitude: -89.6073, accuracyMeters: 12.3456, capturedAt: '2026-11-25T15:00:00.000Z',
    }).subscribe();

    const request = http.expectOne(`${endpoint}/7/evidence`);
    const body = request.request.body as FormData;
    expect(body.get('evidenceType')).toBe('Facade');
    expect(body.get('comments')).toBe('Material en sitio');
    expect(body.get('latitude')).toBe('21.0254');
    expect(body.get('longitude')).toBe('-89.6073');
    expect(body.get('accuracyMeters')).toBe('12.35');
    expect(body.get('capturedAt')).toBe('2026-11-25T15:00:00.000Z');
    expect(body.get('file')).toBeInstanceOf(File);
    request.flush({});
  });

  it('defaults to a delivery photo and omits the position when the device gave none', () => {
    service.upload(7, photo(), '', undefined, { latitude: null, longitude: null, accuracyMeters: null, capturedAt: null }).subscribe();

    const body = http.expectOne(`${endpoint}/7/evidence`).request.body as FormData;
    expect(body.get('evidenceType')).toBe('Delivery');
    expect(body.has('latitude')).toBe(false);
    expect(body.has('capturedAt')).toBe(false);
  });

  it('asks the supervisor waiver with its reason', () => {
    service.waive(7, 'Cliente no permitió fotos en la obra').subscribe();

    const request = http.expectOne(`${endpoint}/7/evidence/waiver`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ reason: 'Cliente no permitió fotos en la obra' });
    request.flush({ incidentId: 1, folio: 'MTZ-INC-000001', orderId: 7, reason: 'x', raisedAtUtc: '2026-11-25T15:00:00Z' });
  });
});
