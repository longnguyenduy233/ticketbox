import { TestBed } from '@angular/core/testing';
import { CountdownTimer } from './countdown-timer';

function isoInSeconds(offsetSeconds: number): string {
  return new Date(Date.now() + offsetSeconds * 1000).toISOString();
}

describe('CountdownTimer', () => {
  it('shows the remaining time in m:ss for a future expiry', async () => {
    const fixture = TestBed.createComponent(CountdownTimer);
    // ~5 minutes out; allow for the sub-second rounding down to 4:59.
    fixture.componentRef.setInput('expiresAt', isoInSeconds(5 * 60));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toMatch(/[45]:\d{2}/);
    expect(text).not.toContain('expired');
  });

  it('renders the expired message and emits expired for a past timestamp', async () => {
    const fixture = TestBed.createComponent(CountdownTimer);
    let emitted = 0;
    fixture.componentInstance.expired.subscribe(() => emitted++);
    fixture.componentRef.setInput('expiresAt', isoInSeconds(-1));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Reservation expired.');
    expect(emitted).toBe(1);
  });

  it('ticks down and emits once when the window elapses', async () => {
    vi.useFakeTimers();
    try {
      const fixture = TestBed.createComponent(CountdownTimer);
      let emitted = 0;
      fixture.componentInstance.expired.subscribe(() => emitted++);
      // Expires 2 seconds from now.
      fixture.componentRef.setInput('expiresAt', new Date(Date.now() + 2000).toISOString());
      fixture.detectChanges();

      // Advance past expiry; the 1s interval updates the clock signal.
      vi.advanceTimersByTime(3000);
      fixture.detectChanges();

      const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
      expect(text).toContain('Reservation expired.');
      expect(emitted).toBe(1);
    } finally {
      vi.useRealTimers();
    }
  });
});
