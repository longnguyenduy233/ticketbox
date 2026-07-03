import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';

/**
 * Reusable reservation countdown. Driven by the backend `expiresAt` timestamp (not a local
 * 5-minute counter) so the frontend stays synchronized with the server's hold window. Ticks
 * once per second and, on reaching zero, shows an expired message and emits `expired` once.
 */
@Component({
  selector: 'tb-countdown-timer',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (isExpired()) {
      <span class="tb-countdown tb-countdown--expired" role="status">Reservation expired.</span>
    } @else {
      <span class="tb-countdown" role="timer" aria-live="polite">
        Reserved — expires in <strong>{{ display() }}</strong>
      </span>
    }
  `,
  styles: `
    .tb-countdown {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-variant-numeric: tabular-nums;
    }
    .tb-countdown--expired {
      color: var(--mat-sys-error, #b3261e);
      font-weight: 600;
    }
  `,
})
export class CountdownTimer {
  // ISO-8601 timestamp of when the reservation expires (from the reservation API).
  readonly expiresAt = input.required<string>();

  // Emitted exactly once when the countdown crosses into the expired state.
  readonly expired = output<void>();

  // Wall-clock signal advanced every second; recomputes the remaining time reactively.
  private readonly now = signal(Date.now());
  private hasEmitted = false;

  protected readonly remainingMs = computed(() =>
    Math.max(0, new Date(this.expiresAt()).getTime() - this.now()),
  );

  protected readonly isExpired = computed(() => this.remainingMs() === 0);

  protected readonly display = computed(() => {
    const totalSeconds = Math.floor(this.remainingMs() / 1000);
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;
    return `${minutes}:${seconds.toString().padStart(2, '0')}`;
  });

  constructor() {
    // setInterval runs outside Angular, but updating the `now` signal schedules change detection.
    const intervalId = setInterval(() => this.now.set(Date.now()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(intervalId));

    // Notify the host a single time when the hold window elapses.
    effect(() => {
      if (this.isExpired() && !this.hasEmitted) {
        this.hasEmitted = true;
        this.expired.emit();
      }
    });
  }
}
