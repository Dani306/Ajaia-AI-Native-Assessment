import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { DocumentSummary } from '../core/models';
import { TimeAgoPipe } from '../shared/time-ago.pipe';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-document-list',
  imports: [RouterLink, DatePipe, TimeAgoPipe, Icon],
  template: `
    <ul class="divide-y divide-line overflow-hidden rounded-lg border border-line bg-white">
      @for (doc of documents(); track doc.id) {
        <li class="group relative flex items-center gap-3 px-4 py-3 hover:bg-canvas/60">
          @if (doc.access === 'owner') {
            <svg icon="file-text" size="18" class="shrink-0 text-accent"></svg>
          } @else {
            <svg icon="users" size="18" class="shrink-0 text-muted"></svg>
          }
          <div class="min-w-0 flex-1">
            <a [routerLink]="['/documents', doc.id]" class="block truncate font-medium after:absolute after:inset-0">{{ doc.title }}</a>
            <p class="truncate text-muted lg:hidden">{{ about(doc) }} · {{ doc.updatedAt | timeAgo }}</p>
          </div>
          @if (doc.access !== 'owner') {
            <span class="badge">{{ doc.access === 'editor' ? 'Can edit' : 'View only' }}</span>
          }
          <span class="w-32 truncate text-muted max-lg:hidden">{{ about(doc) }}</span>
          <time class="w-32 text-right text-muted max-lg:hidden" [attr.datetime]="doc.updatedAt"
            [title]="'Last edited ' + (doc.updatedAt | date: 'medium')">{{ doc.updatedAt | timeAgo }}</time>
          @if (doc.access === 'owner') {
            <button type="button" class="icon-btn relative z-10 hover:text-danger" title="Delete"
              [attr.aria-label]="'Delete ' + doc.title" (click)="remove.emit(doc)">
              <svg icon="trash" size="16"></svg>
            </button>
          } @else {
            <span class="w-8 max-lg:hidden"></span>
          }
        </li>
      }
    </ul>
  `,
})
export class DocumentList {
  readonly documents = input.required<DocumentSummary[]>();
  readonly remove = output<DocumentSummary>();

  /** Who else is involved: the owner, or for your own documents how far they are shared. */
  protected about(doc: DocumentSummary): string {
    if (doc.access !== 'owner') return doc.owner.name;
    return doc.shareCount ? `Shared with ${doc.shareCount}` : 'Private';
  }
}
