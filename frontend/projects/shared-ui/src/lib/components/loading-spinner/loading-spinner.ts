import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

/**
 * Reusable indeterminate loading indicator. OnPush since it only renders from its inputs.
 */
@Component({
  selector: 'tb-loading-spinner',
  standalone: true,
  imports: [MatProgressSpinnerModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="tb-loading-spinner">
      <mat-progress-spinner mode="indeterminate" [diameter]="diameter" />
      @if (message) {
        <p class="tb-loading-spinner__message">{{ message }}</p>
      }
    </div>
  `,
  styles: `
    .tb-loading-spinner {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 12px;
      padding: 24px;
    }
  `,
})
export class LoadingSpinner {
  @Input() diameter = 48;
  @Input() message?: string;
}
