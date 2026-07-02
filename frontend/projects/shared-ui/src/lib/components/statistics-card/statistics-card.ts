import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';

/**
 * Reusable metric tile for the admin dashboard (e.g. Total / Remaining / Reserved / Sold).
 */
@Component({
  selector: 'tb-statistics-card',
  standalone: true,
  imports: [MatCardModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card class="tb-statistics-card" appearance="outlined">
      <mat-card-content class="tb-statistics-card__content">
        @if (icon) {
          <mat-icon class="tb-statistics-card__icon">{{ icon }}</mat-icon>
        }
        <div>
          <div class="tb-statistics-card__label">{{ label }}</div>
          <div class="tb-statistics-card__value">{{ value }}</div>
        </div>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .tb-statistics-card__content {
      display: flex;
      align-items: center;
      gap: 16px;
    }
    .tb-statistics-card__icon {
      font-size: 36px;
      width: 36px;
      height: 36px;
    }
    .tb-statistics-card__label {
      font-size: 0.85rem;
      opacity: 0.7;
    }
    .tb-statistics-card__value {
      font-size: 1.6rem;
      font-weight: 600;
    }
  `,
})
export class StatisticsCard {
  @Input({ required: true }) label!: string;
  @Input({ required: true }) value!: string | number;
  @Input() icon?: string;
}
