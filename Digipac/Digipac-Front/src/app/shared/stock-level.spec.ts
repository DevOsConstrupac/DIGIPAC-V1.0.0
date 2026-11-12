import { TestBed } from '@angular/core/testing';
import { StockLevelBar, stockLevel } from './stock-level';

describe('stockLevel', () => {
  it('is red (critical) at or below the minimum', () => {
    expect(stockLevel(10, 20, 40, 200)).toMatchObject({ tone: 'danger', label: 'Debajo del mínimo', percent: 5, minimumMarker: 10 });
    expect(stockLevel(0, 20, 40, 200)).toMatchObject({ tone: 'danger', label: 'Sin existencia', percent: 0 });
    expect(stockLevel(20, 20, 40, 200).tone).toBe('danger');
  });

  it('is amber at the reorder point and green when sufficient', () => {
    expect(stockLevel(35, 20, 40, 200).tone).toBe('warning');
    expect(stockLevel(150, 20, 40, 200)).toMatchObject({ tone: 'success', label: 'Stock suficiente', percent: 75 });
  });

  it('caps the bar at 100% and scales without a maximum', () => {
    expect(stockLevel(500, 20, 40, 200).percent).toBe(100);
    // Sin máximo: la escala es el doble del punto de reposición (80) → 40.5/80 ≈ 51 %.
    expect(stockLevel(40.5, 20, 40, 0).percent).toBe(51);
  });

  it('is neutral when no thresholds are configured', () => {
    expect(stockLevel(5, 0, 0, 0)).toMatchObject({ tone: 'neutral', minimumMarker: null });
  });
});

describe('StockLevelBar', () => {
  it('renders the semantic fill and the minimum marker', async () => {
    const fixture = TestBed.createComponent(StockLevelBar);
    fixture.componentRef.setInput('available', 10);
    fixture.componentRef.setInput('minimum', 20);
    fixture.componentRef.setInput('maximum', 100);
    fixture.componentRef.setInput('showLabel', true);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const fill = element.querySelector<HTMLElement>('.stock-bar__fill');
    expect(fill?.classList).toContain('stock-bar__fill--danger');
    expect(fill?.style.width).toBe('10%');
    expect(element.querySelector<HTMLElement>('.stock-bar__min')?.style.left).toBe('20%');
    expect(element.textContent).toContain('Debajo del mínimo');
    expect(element.querySelector('[role="meter"]')?.getAttribute('aria-valuenow')).toBe('10');
  });
});
