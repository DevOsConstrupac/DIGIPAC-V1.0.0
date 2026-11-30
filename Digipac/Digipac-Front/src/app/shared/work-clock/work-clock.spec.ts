import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { SessionKeeper, WorkClock } from '../../core/services/session-keeper';
import { WorkClockBadge } from './work-clock';

describe('WorkClockBadge · contador de la barra superior', () => {
  const clock = signal<WorkClock | null>(null);

  async function render() {
    await TestBed.configureTestingModule({
      imports: [WorkClockBadge],
      providers: [provideRouter([]), { provide: SessionKeeper, useValue: { workClock: clock } }],
    }).compileComponents();
    const fixture = TestBed.createComponent(WorkClockBadge);
    fixture.detectChanges();
    return { fixture, host: fixture.nativeElement as HTMLElement };
  }

  it('no se muestra sin reloj checador y muestra tiempo activo y estado cuando lo hay', async () => {
    clock.set(null);
    const { fixture, host } = await render();
    expect(host.querySelector('.work-clock')).toBeNull();

    clock.set({ state: 'active', activeSeconds: 3_725, idleSeconds: 600 });
    fixture.detectChanges();
    const link = host.querySelector('a.work-clock') as HTMLAnchorElement;
    expect(link.textContent).toContain('1:02:05');
    expect(link.textContent).toContain('Activo');
    expect(link.classList.contains('work-clock--active')).toBe(true);
    expect(link.getAttribute('href')).toBe('/time-clock');
    expect(link.title).toContain('Inactivo hoy: 10 min');

    clock.set({ state: 'paused', activeSeconds: 3_725, idleSeconds: 600 });
    fixture.detectChanges();
    expect(link.textContent).toContain('Pausado');
    expect(link.title).toContain('pestaña está oculta');

    clock.set({ state: 'idle', activeSeconds: 3_725, idleSeconds: 900 });
    fixture.detectChanges();
    expect(link.textContent).toContain('Inactivo');
  });
});
