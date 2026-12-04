import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { LabelPipe } from './label.pipe';

/** Coloured pill for a status or priority value. */
@Component({
  selector: 'app-badge',
  imports: [LabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge" [class]="cssClass()">{{ value() | label }}</span>`,
  styles: `
    .badge {
      display: inline-block;
      padding: 2px 10px;
      border-radius: 999px;
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface);
    }
    .open {
      background: #e3f2fd;
      color: #0d47a1;
    }
    .inprogress {
      background: #fff3e0;
      color: #8a4b00;
    }
    .resolved {
      background: #e8f5e9;
      color: #1b5e20;
    }
    .closed {
      background: #eceff1;
      color: #37474f;
    }
    .low {
      background: #eceff1;
      color: #37474f;
    }
    .medium {
      background: #e3f2fd;
      color: #0d47a1;
    }
    .high {
      background: #fff3e0;
      color: #8a4b00;
    }
    .critical {
      background: #ffebee;
      color: #b71c1c;
      font-weight: 600;
    }
  `,
})
export class Badge {
  readonly value = input.required<string>();
  protected readonly cssClass = computed(() => 'badge ' + this.value().toLowerCase());
}
