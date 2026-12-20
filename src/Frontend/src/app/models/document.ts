export type VersionStatus = 'Draft' | 'PendingReview' | 'Approved' | 'Rejected';

export interface DocumentListItem {
  id: string;
  title: string;
  categoryName: string;
  ownerName: string;
  updatedAtUtc: string;
  latestVersionNumber: number;
  latestFileName: string;
  latestStatus: VersionStatus;
}

export interface DocumentDetails {
  id: string;
  title: string;
  categoryId: string;
  categoryName: string;
  ownerId: string;
  ownerName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedVersionId: string | null;
  rowVersion: string;
}

export interface DocumentVersion {
  id: string;
  documentId: string;
  documentTitle: string;
  versionNumber: number;
  fileName: string;
  fileHash: string;
  fileSizeBytes: number;
  changeDescription: string | null;
  uploadedById: string;
  uploadedByName: string;
  uploadedAtUtc: string;
  status: VersionStatus;
  reviewedByName: string | null;
  reviewedAtUtc: string | null;
  rejectionReason: string | null;
  rowVersion: string;
}

export interface AuditEntry {
  id: string;
  action: string;
  actorName: string;
  occurredAtUtc: string;
  versionNumber: number | null;
  details: string | null;
}

export interface IntegrityResult {
  storedHash: string;
  calculatedHash: string;
  isMatch: boolean;
}

export interface StatusCount {
  status: VersionStatus;
  count: number;
}
