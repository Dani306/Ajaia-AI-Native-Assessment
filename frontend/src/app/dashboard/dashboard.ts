import { Component, computed, inject, input, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { messageFrom } from '../core/errors';
import type { DocumentSummary } from '../core/models';
import { ConfirmDialog } from '../shared/confirm-dialog';
import { DocumentList } from './document-list';
import { DocumentsStore } from './documents.store';
import { NewDocumentService } from './new-document.service';
import { Icon } from '../shared/icon';

export type DashboardView = 'home' | 'mine' | 'shared';
const HOME_COUNT = 5;

interface Section {
  /** Left out when it would repeat the page's own heading. */
  heading?: string;
  documents: DocumentSummary[];
  empty: string;
  /** Where to see the rest, when only the latest are listed. */
  allAt?: string;
  total?: number;
}

@Component({
  selector: 'app-dashboard',
  imports: [FormsModule, RouterLink, DocumentList, ConfirmDialog, Icon],
  host: {
    '(window:dragover)': 'dragOver($event)',
    '(window:dragleave)': 'dragLeave($event)',
    '(window:drop)': 'drop($event)',
  },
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
        <p class="w-full text-xs text-muted sm:text-right">
          Import a .txt or .md file up to 1 MB<span class="pointer-coarse:hidden">, or drop it on this page</span>
        </p>
      </header>

      @if (creator.error() || deleteError()) {
        <p class="notice mt-3" role="alert">{{ creator.error() || deleteError() }}</p>
      }

      <div class="relative mt-4">
        <svg icon="search" size="16" class="pointer-events-none absolute top-2.5 left-3 text-muted"></svg>
        <input class="field pl-9" type="search" [placeholder]="view() === 'mine' ? 'Search by name' : 'Search by name or owner'" aria-label="Search documents"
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
          @for (section of sections(); track $index) {
            <section class="mt-8">
              @if (section.heading) {
                <div class="mb-2 flex items-baseline justify-between gap-4">
                  <h2 class="font-semibold">{{ section.heading }}</h2>
                  @if (section.allAt) {
                    <a [routerLink]="section.allAt" class="font-medium text-accent hover:underline">View all {{ section.total }}</a>
                  }
                </div>
              }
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

    @if (dragging()) {
      <div class="pointer-events-none fixed inset-3 z-20 flex items-center justify-center rounded-lg border-2 border-dashed border-accent bg-accent-soft/95 text-base font-medium text-accent-dark">
        Drop a .txt or .md file to import it
      </div>
    }

    <app-confirm-dialog heading="Delete this document?" action="Delete" (confirmed)="delete()">
      “{{ toDelete()?.title }}” will be permanently deleted{{ toDelete()?.shareCount ? ', including for everyone it is shared with' : '' }}.
    </app-confirm-dialog>
  `,
})
export class Dashboard {
  /** Comes from the route's data. */
  readonly view = input<DashboardView>('home');

  protected readonly store = inject(DocumentsStore);
  protected readonly creator = inject(NewDocumentService);
  private readonly auth = inject(AuthService);
  private readonly dialog = viewChild.required(ConfirmDialog);

  protected readonly query = signal('');
  protected readonly toDelete = signal<DocumentSummary | null>(null);
  protected readonly deleteError = signal('');
  protected readonly dragging = signal(false);

  protected readonly heading = computed(() => {
    if (this.view() === 'mine') return 'My documents';
    if (this.view() === 'shared') return 'Shared with me';
    return `Welcome back, ${this.auth.user()?.name.split(' ')[0] ?? ''}`;
  });

  protected readonly sections = computed<Section[]>(() => {
    const [all, owned, shared] = [this.store.all(), this.store.owned(), this.store.shared()];

    const query = this.query().trim().toLowerCase();
    if (query) {
      const pool = { home: all, mine: owned, shared }[this.view()];
      const matches = pool.filter((d) => `${d.title} ${d.owner.name}`.toLowerCase().includes(query));
      return [{ heading: 'Search results', documents: matches, empty: `No documents match “${this.query().trim()}”.` }];
    }

    const mine = { documents: owned, empty: 'You have no documents yet. Create one or import a file to get started.' };
    const others = { documents: shared, empty: 'Documents that other people share with you will appear here.' };
    if (this.view() === 'mine') return [mine];
    if (this.view() === 'shared') return [others];
    return [
      { ...mine, ...this.latest(owned, '/mine'), heading: 'My documents' },
      { ...others, ...this.latest(shared, '/shared'), heading: 'Shared with me' },
    ];
  });

  /** The list arrives newest first. */
  private latest(documents: DocumentSummary[], allAt: string): Partial<Section> {
    if (documents.length <= HOME_COUNT) return {};
    return { documents: documents.slice(0, HOME_COUNT), allAt, total: documents.length };
  }

  protected importFrom(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = ''; // lets the same file be chosen again
    if (file) void this.creator.import(file);
  }

  protected dragOver(event: DragEvent): void {
    if (!event.dataTransfer?.types.includes('Files')) return; // for example, dragged text
    event.preventDefault(); // without this the browser would open the file instead
    this.dragging.set(true);
  }

  protected dragLeave(event: DragEvent): void {
    if (!event.relatedTarget) this.dragging.set(false); // left the window, not just an element
  }

  protected drop(event: DragEvent): void {
    if (!this.dragging()) return;
    event.preventDefault();
    this.dragging.set(false);
    const files = event.dataTransfer?.files;
    if (files?.length) void this.creator.importDropped(files);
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
