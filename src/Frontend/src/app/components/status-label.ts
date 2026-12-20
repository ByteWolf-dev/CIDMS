import { Component, computed, input } from '@angular/core';
import { VersionStatus } from '../models/document';

@Component({
  selector: 'app-status-label',
  template: `<span [class]="status()">{{ text() }}</span>`,
  styles: `
    span {
      padding: 2px 10px;
      border-radius: 12px;
      font-size: 0.85rem;
      white-space: nowrap;
    }
    .Draft {
      background: #e8ecf0;
      color: #3c4956;
    }
    .PendingReview {
      background: #fff0cc;
      color: #6b4a00;
    }
    .Approved {
      background: #dcf3e3;
      color: #14532d;
    }
    .Rejected {
      background: #fde4e1;
      color: #8c1d18;
    }
  `,
})
export class StatusLabel {
  readonly status = input.required<VersionStatus>();
  protected readonly text = computed(() =>
    this.status() === 'PendingReview' ? 'Pending review' : this.status(),
  );
}
