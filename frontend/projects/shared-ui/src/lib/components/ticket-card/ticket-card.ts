import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';

/**
 * Reusable ticket category card: shows name, price, remaining inventory, and a Buy button.
 * Presentational only — it emits `buy` and lets the container handle navigation/dispatch.
 */
@Component({
  selector: 'tb-ticket-card',
  standalone: true,
  imports: [CurrencyPipe, MatButtonModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card class="tb-ticket-card" appearance="outlined">
      <mat-card-header>
        <mat-card-title>{{ name() }}</mat-card-title>
        <mat-card-subtitle>{{ price() | currency: 'VND' : 'symbol' : '1.0-0' }}</mat-card-subtitle>
      </mat-card-header>
      <mat-card-content>
        <p class="tb-ticket-card__remaining" [class.tb-ticket-card__remaining--out]="soldOut()">
          {{ soldOut() ? 'Sold out' : remainingQuantity() + ' of ' + totalQuantity() + ' left' }}
        </p>
      </mat-card-content>
      <mat-card-actions align="end">
        <button
          matButton="filled"
          [disabled]="buyDisabled()"
          (click)="buy.emit()"
        >
          Buy
        </button>
      </mat-card-actions>
    </mat-card>
  `,
  styles: `
    .tb-ticket-card {
      height: 100%;
    }
    .tb-ticket-card__remaining {
      font-weight: 500;
    }
    .tb-ticket-card__remaining--out {
      opacity: 0.6;
    }
  `,
})
export class TicketCard {
  readonly name = input.required<string>();
  readonly price = input.required<number>();
  readonly remainingQuantity = input.required<number>();
  readonly totalQuantity = input.required<number>();

  // Set when the sale isn't open (NotYetOpen/SoldOut) to block purchase regardless of inventory.
  readonly saleClosed = input<boolean>(false);

  readonly buy = output<void>();

  protected readonly soldOut = computed(() => this.remainingQuantity() <= 0);
  protected readonly buyDisabled = computed(() => this.soldOut() || this.saleClosed());
}
