import { TestBed } from '@angular/core/testing';
import { Pager, clampPage, pageCount, pageWindow, paginate } from './pager';

describe('pager helpers', () => {
  it('slices only the current page so the DOM never receives the whole catalog', () => {
    const items = Array.from({ length: 1234 }, (_, index) => index + 1);
    expect(paginate(items, 1, 50)).toHaveLength(50);
    expect(paginate(items, 25, 50)).toEqual(items.slice(1200, 1234));
    expect(paginate(items, 99, 50)).toEqual(items.slice(1200, 1234)); // fuera de rango → última página
    expect(paginate([], 3, 50)).toEqual([]);
  });

  it('computes page counts and clamps pages', () => {
    expect(pageCount(0, 50)).toBe(1);
    expect(pageCount(101, 50)).toBe(3);
    expect(clampPage(0, 101, 50)).toBe(1);
    expect(clampPage(7, 101, 50)).toBe(3);
  });

  it('shows a compact window with the first and last page always reachable', () => {
    expect(pageWindow(1, 1)).toEqual([1]);
    expect(pageWindow(2, 5)).toEqual([1, 2, 3, 4, 5]);
    expect(pageWindow(7, 20)).toEqual([1, null, 5, 6, 7, 8, 9, null, 20]);
  });
});

describe('Pager', () => {
  async function create(total: number, page = 1, size = 50) {
    await TestBed.configureTestingModule({ imports: [Pager] }).compileComponents();
    const fixture = TestBed.createComponent(Pager);
    fixture.componentRef.setInput('total', total);
    fixture.componentInstance.page.set(page);
    fixture.componentInstance.pageSize.set(size);
    await fixture.whenStable();
    return fixture;
  }

  it('renders the range and jumps to first/last page', async () => {
    const fixture = await create(1234, 3);
    const host = fixture.nativeElement as HTMLElement;
    expect(host.textContent).toContain('101–150 de 1,234');

    (host.querySelector('[aria-label="Última página"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect(fixture.componentInstance.page()).toBe(25);
    expect(host.textContent).toContain('1,201–1,234 de 1,234');
    expect((host.querySelector('[aria-label="Página siguiente"]') as HTMLButtonElement).disabled).toBe(true);
  });

  it('keeps the first visible item when the page size changes', async () => {
    const fixture = await create(1234, 5); // primer elemento visible: 201
    fixture.componentInstance.resize('100');
    expect(fixture.componentInstance.pageSize()).toBe(100);
    expect(fixture.componentInstance.page()).toBe(3); // 201–300

    fixture.componentInstance.go(Number.NaN);
    expect(fixture.componentInstance.page()).toBe(3);
  });
});
