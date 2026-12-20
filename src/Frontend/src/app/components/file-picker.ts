import { Component, model, signal } from '@angular/core';

const MAX_SIZE_BYTES = 10 * 1024 * 1024;

@Component({
  selector: 'app-file-picker',
  template: `
    <label for="file">PDF file (at most 10 MiB)</label>
    <input id="file" type="file" accept=".pdf,application/pdf" (change)="select($event)" />
    @if (error()) {
      <span class="error" role="alert">{{ error() }}</span>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 6px;
      margin: 4px 0 12px;
    }
  `,
})
export class FilePicker {
  readonly file = model<File | null>(null);
  protected readonly error = signal('');

  protected select(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0] ?? null;
    const isPdf = file?.name.toLowerCase().endsWith('.pdf');

    this.error.set('');
    if (file && !isPdf) {
      this.error.set('Please select a PDF file.');
    } else if (file && file.size > MAX_SIZE_BYTES) {
      this.error.set('The file is larger than 10 MiB.');
    }
    this.file.set(this.error() ? null : file);
  }
}
