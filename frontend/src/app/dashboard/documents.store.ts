import { computed, inject, Injectable, signal } from '@angular/core';
import { DocumentsService } from '../core/documents.service';
import { messageFrom } from '../core/errors';
import type { DocumentSummary } from '../core/models';

/** The document list shared by the sidebar and dashboard. Lives as long as the shell. */
@Injectable()
export class DocumentsStore {
  private readonly api = inject(DocumentsService);
  private readonly documents = signal<DocumentSummary[]>([]);

  readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  readonly error = signal('');
  readonly all = this.documents.asReadonly();
  readonly owned = computed(() => this.documents().filter((d) => d.access === 'owner'));
  readonly shared = computed(() => this.documents().filter((d) => d.access !== 'owner'));

  async load(): Promise<void> {
    this.status.set('loading');
    try {
      this.documents.set(await this.api.list());
      this.status.set('ready');
    } catch (error) {
      this.error.set(messageFrom(error));
      this.status.set('error');
    }
  }

  async delete(id: string): Promise<void> {
    await this.api.delete(id);
    this.documents.update((list) => list.filter((d) => d.id !== id));
  }
}
