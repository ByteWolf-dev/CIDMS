import { Component, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { DocumentVersion } from '../models/document';
import { AuthService } from '../services/auth.service';
import { NotificationService } from '../services/notification.service';
import { VersionService } from '../services/version.service';
import { RejectDialog } from './reject-dialog';

/** Approve and reject buttons. Used by the review queue and the document page. */
@Component({
  selector: 'app-review-actions',
  imports: [MatButtonModule],
  template: `
    @if (version().uploadedById === auth.user()?.id) {
      <span class="muted">Your own upload: someone else must review it</span>
    } @else {
      <div class="actions">
        <button mat-flat-button type="button" [disabled]="pending()" (click)="approve()">
          {{ pending() ? 'Approving…' : 'Approve' }}
        </button>
        <button mat-stroked-button type="button" [disabled]="pending()" (click)="reject()">
          Reject
        </button>
      </div>
    }
  `,
})
export class ReviewActions {
  protected readonly auth = inject(AuthService);
  private readonly versions = inject(VersionService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);

  readonly version = input.required<DocumentVersion>();
  /** The parent should load its data again. */
  readonly changed = output<void>();
  protected readonly pending = signal(false);

  protected approve(): void {
    this.pending.set(true);
    this.versions.approve(this.version()).subscribe({
      next: () => {
        this.pending.set(false);
        this.notifications.success('Version approved.');
        this.changed.emit();
      },
      error: (error) => {
        this.pending.set(false);
        this.notifications.error(error, () => this.changed.emit());
      },
    });
  }

  protected reject(): void {
    // Reload in any case: after a conflict the user cancels the dialog and should see the current state.
    this.dialog
      .open(RejectDialog, { data: this.version() })
      .afterClosed()
      .subscribe((rejected) => {
        if (rejected) {
          this.notifications.success('Version rejected.');
        }
        this.changed.emit();
      });
  }
}
