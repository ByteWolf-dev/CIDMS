import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { EditDocumentDialog } from '../components/edit-document-dialog';
import { ReviewActions } from '../components/review-actions';
import { StatusLabel } from '../components/status-label';
import { UploadVersionDialog } from '../components/upload-version-dialog';
import { AuditEntry, DocumentDetails, DocumentVersion, IntegrityResult } from '../models/document';
import { AuthService } from '../services/auth.service';
import { DocumentService } from '../services/document.service';
import { errorMessage } from '../services/error-message';
import { NotificationService } from '../services/notification.service';
import { VersionService } from '../services/version.service';

@Component({
  selector: 'app-document-detail-page',
  imports: [DatePipe, DecimalPipe, MatButtonModule, ReviewActions, RouterLink, StatusLabel],
  templateUrl: './document-detail-page.html',
  styleUrl: './document-detail-page.scss',
})
export class DocumentDetailPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly documents = inject(DocumentService);
  private readonly versionService = inject(VersionService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);

  /** Comes from the route documents/:id */
  readonly id = input.required<string>();

  protected readonly document = signal<DocumentDetails | null>(null);
  protected readonly versions = signal<DocumentVersion[]>([]);
  protected readonly audit = signal<AuditEntry[] | null>(null);
  protected readonly integrity = signal<Record<string, IntegrityResult>>({});
  protected readonly error = signal('');
  protected readonly pending = signal(false);
  protected readonly isOwner = computed(() => this.document()?.ownerId === this.auth.user()?.id);
  protected readonly publishedVersion = computed(() =>
    this.versions().find((version) => version.id === this.document()?.publishedVersionId),
  );

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    forkJoin({
      document: this.documents.get(this.id()),
      versions: this.documents.getVersions(this.id()),
    }).subscribe({
      next: ({ document, versions }) => {
        this.document.set(document);
        this.versions.set(versions);
        this.integrity.set({});
        this.loadAudit();
      },
      error: (error) => this.error.set(errorMessage(error)),
    });
  }

  protected edit(): void {
    this.openDialog(EditDocumentDialog, 'Document saved.');
  }

  protected uploadVersion(): void {
    this.openDialog(UploadVersionDialog, 'New draft version uploaded.');
  }

  protected submit(version: DocumentVersion): void {
    this.pending.set(true);
    this.versionService.submit(version).subscribe({
      next: () => {
        this.pending.set(false);
        this.notifications.success('Version submitted for review.');
        this.load();
      },
      error: (error) => {
        this.pending.set(false);
        this.notifications.error(error, () => this.load());
      },
    });
  }

  protected checkIntegrity(version: DocumentVersion): void {
    this.versionService.checkIntegrity(version.id).subscribe({
      next: (result) => this.integrity.update((results) => ({ ...results, [version.id]: result })),
      error: (error) => this.notifications.error(error, () => this.load()),
    });
  }

  /** "VersionUploaded" -> "Version uploaded" */
  protected actionText(action: string): string {
    const words = action.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return words.charAt(0).toUpperCase() + words.slice(1);
  }

  private loadAudit(): void {
    if (!this.isOwner() && !this.auth.canReview()) {
      return; // the server would answer 403
    }
    this.documents.getAudit(this.id()).subscribe({
      next: (entries) => this.audit.set(entries),
      error: (error) => this.notifications.error(error, () => this.load()),
    });
  }

  private openDialog(
    dialog: typeof EditDocumentDialog | typeof UploadVersionDialog,
    message: string,
  ): void {
    this.dialog
      .open<EditDocumentDialog | UploadVersionDialog>(dialog, { data: this.document() })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.notifications.success(message);
        }
        this.load(); // also after a cancel, because the dialog may have shown a conflict
      });
  }
}
