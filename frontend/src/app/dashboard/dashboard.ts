import { Component, computed, inject, input, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../core/auth.service';
import { messageFrom } from '../core/errors';
import type { DocumentSummary } from '../core/models';
import { ConfirmDialog } from '../shared/confirm-dialog';
import { DocumentList } from './document-list';
import { DocumentsStore } from './documents.store';
import { NewDocumentService } from './new-document.service';
import { Icon } from '../shared/icon';

export type DashboardView = 'recent' | 'mine' | 'shared';
const RECENT_COUNT = 5;

interface Section {
  heading: string;
  documents: DocumentSummary[];
  empty: string;
}

@Component({
  selector: 'app-dashboard',
  imports: [FormsModule, DocumentList, ConfirmDialog, Icon],
  template: `
    <div class="mx-auto max-w-4xl px-4 py-6 md:px-8 md:py-10">
      <header class="flex flex-wrap items-center gap-x-4 gap-y-3">
        <h1 class="mr-auto text-2xl font-semibold">{{ heading() }}</h1>
        <div class="flex gap-2">
          <button type="button" class="btn" [disabled]="creator.busy()" (click)="file.click()">
            <svg icon="upload" size="16"></svg>
            {{ creator.busy() === 'importing' ? 'Importing…' : 'Import file' }}
          </button>
          <button type="button" class="btn btn-primary" [disabled]="creator.busy()" (click)="creator.create()">
            <svg icon="plus" size="16"></svg>
            {{ creator.busy() === 'creating' ? 'Creating…' : 'New document' }}
          </button>
          <input #file type="file" accept=".txt,.md" hidden (change)="importFrom(file)" />
        </div>
        <p class="w-full text-xs sm:text-right text-muted">Import .txt or .md files, up to 1 MB</p>
      </header>

      @if (creator.error() || deleteError()) {
        <p class="notice mt-3" role="alert">{{ creator.error() || deleteError() }}</p>
      }

      <div class="relative mt-4">
        <svg icon="search" size="16" class="pointer-events-none absolute top-2.5 left-3 text-muted"></svg>
        <input class="field pl-9" type="search" placeholder="Search by name or owner" aria-label="Search documents"
          [(ngModel)]="query" />
      </div>

      @switch (store.status()) {
        @case ('loading') {
          <div class="mt-8 space-y-px overflow-hidden rounded-lg border border-line" role="status" aria-label="Loading documents">
            @for (row of [1, 2, 3]; track row) {
              <div class="flex h-14 items-center bg-white px-4"><div class="h-3 w-1/3 animate-pulse rounded bg-line"></div></div>
            }
          </div>
        }
        @case ('error') {
          <div class="mt-8 rounded-lg border border-line bg-white p-8 text-center">
            <p>{{ store.error() }}</p>
            <button type="button" class="btn mt-4" (click)="store.load()">Try again</button>
          </div>
        }
        @default {
          @for (section of sections(); track section.heading) {
            <section class="mt-8">
              <h2 class="mb-2 font-semibold">{{ section.heading }}</h2>
              @if (section.documents.length) {
                <app-document-list [documents]="section.documents" (remove)="askToDelete($event)" />
              } @else {
                <p class="rounded-lg border border-dashed border-line px-4 py-8 text-center text-muted">{{ section.empty }}</p>
              }
            </section>
          }
        }
      }
    </div>

    <app-confirm-dialog heading="Delete this document?" action="Delete" (confirmed)="delete()">
      “{{ toDelete()?.title }}” will be permanently deleted{{ toDelete()?.shareCount ? ', including for everyone it is shared with' : '' }}.
    </app-confirm-dialog>
  `,
})
export class Dashboard {
  /** Comes from the route's data. */
  readonly view = input<DashboardView>('recent');

  protected readonly store = inject(DocumentsStore);
  protected readonly creator = inject(NewDocumentService);
  private readonly auth = inject(AuthService);
  private readonly dialog = viewChild.required(ConfirmDialog);

  protected readonly query = signal('');
  protected readonly toDelete = signal<DocumentSummary | null>(null);
  protected readonly deleteError = signal('');

  protected readonly heading = computed(() => {
    if (this.view() === 'mine') return 'My documents';
    if (this.view() === 'shared') return 'Shared with me';
    return `Welcome back, ${this.auth.user()?.name.split(' ')[0] ?? ''}`;
  });

  protected readonly sections = computed<Section[]>(() => {
    const { all, owned, shared } = { all: this.store.all(), owned: this.store.owned(), shared: this.store.shared() };
    const mine = { heading: 'My documents', documents: owned, empty: 'You have no documents yet. Create one or import a file.' };
    const others = { heading: 'Shared with me', documents: shared, empty: 'Nothing has been shared with you yet.' };

    const query = this.query().trim().toLowerCase();
    if (query) {
      const pool = { recent: all, mine: owned, shared }[this.view()];
      const matches = pool.filter((d) => `${d.title} ${d.owner.name}`.toLowerCase().includes(query));
      return [{ heading: 'Search results', documents: matches, empty: `No documents match “${this.query().trim()}”.` }];
    }
    if (this.view() === 'mine') return [{ ...mine, heading: 'All my documents' }];
    if (this.view() === 'shared') return [{ ...others, heading: 'Documents other people own' }];
    // With only a few documents, a separate "recent" list would just repeat them.
    const recent = { heading: 'Recently edited', documents: all.slice(0, RECENT_COUNT), empty: '' };
    return all.length > RECENT_COUNT ? [recent, mine, others] : [mine, others];
  });

  protected importFrom(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = ''; // lets the same file be chosen again
    if (file) void this.creator.import(file);
  }

  protected askToDelete(document: DocumentSummary): void {
    this.toDelete.set(document);
    this.dialog().open();
  }

  protected async delete(): Promise<void> {
    const document = this.toDelete();
    if (!document) return;
    this.deleteError.set('');
    try {
      await this.store.delete(document.id);
    } catch (error) {
      this.deleteError.set(messageFrom(error));
    }
  }
}
