import { Component, computed, type ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DocumentsService } from '../core/documents.service';
import { messageFrom } from '../core/errors';
import type { Permission, Share, User } from '../core/models';
import { Avatar } from '../shared/avatar';
import { Icon } from '../shared/icon';

const verb = (permission: Permission) => (permission === 'editor' ? 'edit' : 'view');

@Component({
  selector: 'app-share-dialog',
  imports: [FormsModule, Avatar, Icon],
  template: `
    <dialog #dialog class="dialog max-w-md" aria-labelledby="share-title">
      <h2 id="share-title" class="text-base font-semibold break-words">Share “{{ title() }}”</h2>
      <p class="mt-1 text-muted">Viewers can read it. Editors can also change and rename it.</p>

      <div class="min-h-36">
      @if (loading()) {
        <p class="mt-4 text-muted" role="status">Loading…</p>
      } @else {
        @if (available().length) {
          <form class="mt-4 flex flex-wrap gap-2" (ngSubmit)="add()">
            <select class="field max-sm:basis-full sm:w-auto sm:min-w-40 sm:flex-1" name="person" aria-label="Person" [(ngModel)]="person">
              <option value="" disabled>Choose a person</option>
              @for (user of available(); track user.id) {
                <option [value]="user.id">{{ user.name }} ({{ user.email }})</option>
              }
            </select>
            <select class="field w-auto! max-sm:flex-1" name="permission" aria-label="Access" [(ngModel)]="permission">
              <option value="viewer">Can view</option>
              <option value="editor">Can edit</option>
            </select>
            <button class="btn btn-primary" [disabled]="!person() || busy()">Share</button>
          </form>
        } @else if (shares().length) {
          <p class="mt-4 text-muted">Everyone already has access.</p>
        }

        <h3 class="mt-5 mb-1 text-muted">People with access</h3>
        <ul class="divide-y divide-line">
          <li class="flex items-center gap-3 py-2.5">
            <app-avatar [name]="owner().name" />
            <span class="min-w-0 flex-1 truncate font-medium">{{ owner().name }} (you)</span>
            <span class="text-muted">Owner</span>
          </li>
          @for (share of shares(); track share.user.id) {
            <li class="flex items-center gap-3 py-2.5">
              <app-avatar [name]="share.user.name" />
              <span class="min-w-0 flex-1 truncate font-medium">{{ share.user.name }}</span>
              <select class="h-8 rounded-md border border-line px-2" [attr.aria-label]="'Access for ' + share.user.name"
                [ngModel]="share.permission" (ngModelChange)="change(share, $event)" [disabled]="busy()">
                <option value="viewer">Can view</option>
                <option value="editor">Can edit</option>
              </select>
              <button type="button" class="icon-btn hover:text-danger" title="Remove access" [disabled]="busy()"
                [attr.aria-label]="'Remove ' + share.user.name" (click)="remove(share)">
                <svg icon="x" size="16"></svg>
              </button>
            </li>
          }
        </ul>
      }
      </div>
      @if (error()) {
        <p class="notice mt-3 break-words" role="alert">{{ error() }}</p>
      }
      <p class="mt-2 min-h-5 text-accent-dark" role="status">{{ message() }}</p>
      <div class="mt-3 flex items-center justify-between gap-2 border-t border-line pt-4">
        <button type="button" class="btn" title="Only people with access can open it" (click)="copyLink()">
          <svg icon="link" size="16"></svg> Copy link
        </button>
        <button type="button" class="btn" (click)="dialog.close()">Done</button>
      </div>
    </dialog>
  `,
})
export class ShareDialog {
  readonly documentId = input.required<string>();
  readonly title = input.required<string>();
  readonly owner = input.required<User>();
  readonly shareCount = output<number>();

  private readonly api = inject(DocumentsService);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  private readonly users = signal<User[]>([]);
  protected readonly shares = signal<Share[]>([]);
  protected readonly available = computed(() =>
    this.users().filter((user) => !this.shares().some((share) => share.user.id === user.id)),
  );
  protected readonly person = signal('');
  protected readonly permission = signal<Permission>('viewer');
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  /** Confirms the last change, which is otherwise easy to miss. */
  protected readonly message = signal('');

  async open(): Promise<void> {
    this.loading.set(true);
    this.dialog().nativeElement.showModal();
    await this.run(async () => {
      const [users, shares] = await Promise.all([this.api.otherUsers(), this.api.shares(this.documentId())]);
      this.users.set(users);
      this.shares.set(shares);
    });
    this.loading.set(false);
  }

  protected add(): Promise<void> {
    return this.run(async () => {
      const name = this.users().find((user) => user.id === this.person())?.name;
      await this.api.share(this.documentId(), this.person(), this.permission());
      this.person.set('');
      await this.refresh();
      this.message.set(`${name} can now ${verb(this.permission())} this document.`);
    });
  }

  protected change(share: Share, permission: Permission): Promise<void> {
    return this.run(async () => {
      await this.api.share(this.documentId(), share.user.id, permission);
      await this.refresh();
      this.message.set(`${share.user.name} can now ${verb(permission)} this document.`);
    });
  }

  protected remove(share: Share): Promise<void> {
    return this.run(async () => {
      await this.api.revoke(this.documentId(), share.user.id);
      await this.refresh();
      this.message.set(`${share.user.name} no longer has access.`);
    });
  }

  protected async copyLink(): Promise<void> {
    const link = `${location.origin}/documents/${this.documentId()}`;
    try {
      await navigator.clipboard.writeText(link);
      this.error.set('');
      this.message.set('Link copied. Only people with access can open it.');
    } catch {
      this.message.set('');
      this.error.set(`The browser didn't allow copying. The link is ${link}`);
    }
  }

  private async refresh(): Promise<void> {
    this.shares.set(await this.api.shares(this.documentId()));
    this.shareCount.emit(this.shares().length);
  }

  private async run(action: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(messageFrom(error));
    } finally {
      this.busy.set(false);
    }
  }
}
