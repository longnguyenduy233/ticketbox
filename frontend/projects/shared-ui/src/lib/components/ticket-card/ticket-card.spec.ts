import { TestBed } from '@angular/core/testing';
import { TicketCard } from './ticket-card';

describe('TicketCard', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TicketCard],
    }).compileComponents();
  });

  it('renders name and remaining inventory', async () => {
    const fixture = TestBed.createComponent(TicketCard);
    fixture.componentRef.setInput('name', 'VIP');
    fixture.componentRef.setInput('price', 2000000);
    fixture.componentRef.setInput('remainingQuantity', 90);
    fixture.componentRef.setInput('totalQuantity', 100);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('VIP');
    expect(text).toContain('90 of 100 left');
  });

  it('disables Buy and shows Sold out when no inventory remains', async () => {
    const fixture = TestBed.createComponent(TicketCard);
    fixture.componentRef.setInput('name', 'VIP');
    fixture.componentRef.setInput('price', 2000000);
    fixture.componentRef.setInput('remainingQuantity', 0);
    fixture.componentRef.setInput('totalQuantity', 100);
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Sold out');
    expect(el.querySelector('button')?.disabled).toBe(true);
  });

  it('emits buy when the button is clicked', async () => {
    const fixture = TestBed.createComponent(TicketCard);
    fixture.componentRef.setInput('name', 'VIP');
    fixture.componentRef.setInput('price', 2000000);
    fixture.componentRef.setInput('remainingQuantity', 5);
    fixture.componentRef.setInput('totalQuantity', 100);
    await fixture.whenStable();

    let emitted = false;
    fixture.componentInstance.buy.subscribe(() => (emitted = true));
    fixture.nativeElement.querySelector('button')!.click();

    expect(emitted).toBe(true);
  });
});
