import { TestBed } from '@angular/core/testing';
import { LoadingSpinner } from './loading-spinner';

describe('LoadingSpinner', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoadingSpinner],
    }).compileComponents();
  });

  it('should create with a default diameter', () => {
    const fixture = TestBed.createComponent(LoadingSpinner);
    expect(fixture.componentInstance).toBeTruthy();
    expect(fixture.componentInstance.diameter).toBe(48);
  });

  it('should show a message when provided', async () => {
    const fixture = TestBed.createComponent(LoadingSpinner);
    fixture.componentInstance.message = 'Loading tickets...';
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Loading tickets...');
  });
});
