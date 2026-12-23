import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DocumentsService } from '../core/documents.service';
import { messageFrom } from '../core/errors';

const MAX_FILE_BYTES = 1024 * 1024;

/** Creates or imports a document and opens it. One at a time, so double clicks make one document. */
@Injectable()
export class NewDocumentService {
  private readonly api = inject(DocumentsService);
  private readonly router = inject(Router);
  readonly busy = signal<'creating' | 'importing' | null>(null);
  readonly error = signal('');

  create(): Promise<void> {
    return this.run('creating', () => this.api.create());
  }

  import(file: File): Promise<void> {
    // The server checks again; this only gives a faster answer.
    if (!/\.(txt|md)$/i.test(file.name)) {
      return this.fail('Only .txt and .md files can be imported.');
    }
    if (file.size > MAX_FILE_BYTES) return this.fail('Files can be up to 1 MB.');
    return this.run('importing', () => this.api.import(file));
  }

  private async run(kind: 'creating' | 'importing', make: () => Promise<{ id: string }>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(kind);
    this.error.set('');
    try {
      const { id } = await make();
      await this.router.navigate(['/documents', id]);
    } catch (error) {
      this.error.set(messageFrom(error));
    } finally {
      this.busy.set(null);
    }
  }

  private async fail(message: string): Promise<void> {
    this.error.set(message);
  }
}
