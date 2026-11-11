import { Truck } from 'lucide-angular';
import { buildSections, cardNumber } from './dashboard';

const card = (area: 'commercial' | 'logistics' | 'supply' | 'admin', route: string) =>
  ({ area, route, icon: Truck, title: route, description: '', access: 'sales' }) as const;

describe('Dashboard numbering', () => {
  it('numbers visible cards consecutively across sections, without gaps', () => {
    // Un rol que solo ve 3 módulos de áreas distintas: 01, 02, 03 (no 01, 06, 11).
    const sections = buildSections([card('commercial', '/sales'), card('supply', '/inventory'), card('admin', '/support')]);

    expect(sections.map((section) => section.title)).toEqual(['Comercial', 'Inventario y abasto', 'Administración y soporte']);
    const numbers = sections.flatMap((section) => section.modules.map((_, index) => cardNumber(section.offset + index)));
    expect(numbers).toEqual(['01', '02', '03']);
  });

  it('orders sections by business flow regardless of input order and skips empty areas', () => {
    const sections = buildSections([card('admin', '/it'), card('logistics', '/routes'), card('logistics', '/tracking')]);

    expect(sections.map((section) => [section.title, section.offset])).toEqual([
      ['Operación logística', 0],
      ['Administración y soporte', 2],
    ]);
  });
});
