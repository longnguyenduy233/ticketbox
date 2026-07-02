import { TestBed } from '@angular/core/testing';
import { StatisticsCard } from './statistics-card';

describe('StatisticsCard', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StatisticsCard],
    }).compileComponents();
  });

  it('should create', () => {
    const fixture = TestBed.createComponent(StatisticsCard);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render the provided label and value', async () => {
    const fixture = TestBed.createComponent(StatisticsCard);
    fixture.componentRef.setInput('label', 'Remaining');
    fixture.componentRef.setInput('value', 500);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Remaining');
    expect(text).toContain('500');
  });
});
