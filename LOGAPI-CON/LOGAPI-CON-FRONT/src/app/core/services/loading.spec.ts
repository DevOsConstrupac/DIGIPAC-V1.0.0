import { TestBed } from '@angular/core/testing';
import { Subject, throwError } from 'rxjs';
import { Spinner } from '../../shared/spinner/spinner';
import { LoadingService } from './loading';

describe('LoadingService', () => {
  it('stays active while any tracked operation is pending and resets its label', () => {
    const service = TestBed.inject(LoadingService);
    const first = new Subject<number>();
    const second = new Subject<number>();

    service.track(first, 'Moviendo órdenes…').subscribe();
    service.track(second).subscribe();
    expect(service.active()).toBe(true);
    expect(service.label()).toBe('Moviendo órdenes…');

    first.complete();
    expect(service.active()).toBe(true);
    second.complete();
    expect(service.active()).toBe(false);
    expect(service.label()).toBe('Cargando…');
  });

  it('closes the operation when the source fails and never goes below zero', () => {
    const service = TestBed.inject(LoadingService);
    service.track(throwError(() => new Error('falla'))).subscribe({ error: () => undefined });
    expect(service.active()).toBe(false);
    service.end();
    expect(service.active()).toBe(false);
  });
});

describe('Spinner', () => {
  it('announces its label to screen readers and sizes itself', async () => {
    const fixture = TestBed.createComponent(Spinner);
    fixture.componentRef.setInput('size', 'lg');
    fixture.componentRef.setInput('label', 'Cargando órdenes…');
    fixture.detectChanges();
    await fixture.whenStable();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.getAttribute('role')).toBe('status');
    expect(host.textContent).toContain('Cargando órdenes…');
    expect(host.style.getPropertyValue('--spinner-size')).toBe('56px');
  });
});
