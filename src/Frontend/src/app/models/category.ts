export interface Category {
  id: string;
  name: string;
  description: string | null;
  /** Base64 concurrency token. Sent back unchanged on update and delete. */
  rowVersion: string;
}
