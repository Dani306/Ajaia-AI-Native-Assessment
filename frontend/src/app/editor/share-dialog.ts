import { Component, computed, type ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DocumentsService } from '../core/documents.service';
import { messageFrom } from '../core/errors';
import type { Permission, Share, User } from '../core/models';
import { Avatar } from '../shared/avatar';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-share-dialog',
  imports: [FormsModule, Avatar, Icon],
  template: `
    <dialog #dialog class="w-full max-w-md rounded-lg p-5 shadow-xl" aria-labelledby="share-title">
      <div class="flex items-start gap-3">
        <h2 id="share-title" class="min-w-0 flex-1 text-base font-semibold break-words">Share “{{ title() }}”</h2>
        <button type="button" class="icon-btn -mt-1 -mr-1" aria-label="Close" (click)="dialog.close()">
          <svg icon="x" size="18"></svg>
        </button>
      </div>

      @if (loading()) {
        <p class="mt-4 text-muted" role="status">Loading…</p>
      } @else {
        @if (available().length) {
          <form class="mt-4 flex flex-wrap gap-2" (ngSubmit)="add()">
            <select class="field min-w-40 flex-1" name="person" aria-label="Person" [(ngModel)]="person">
              <option value="" disabled>Choose a person</option>
              @for (user of available(); track user.id) {
                <option [value]="user.id">{{ user.name }} ({{ user.email }})</option>
              }
            </select>
            <select class="field w-auto!" name="permission" aria-label="Access" [(ngModel)]="permission">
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
      @if (error()) {
        <p class="notice mt-3" role="alert">{{ error() }}</p>
      }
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
      await this.api.share(this.documentId(), this.person(), this.permission());
      this.person.set('');
      await this.refresh();
    });
  }

  protected change(share: Share, permission: Permission): Promise<void> {
    return this.run(async () => {
      await this.api.share(this.documentId(), share.user.id, permission);
      await this.refresh();
    });
  }

  protected remove(share: Share): Promise<void> {
    return this.run(async () => {
      await this.api.revoke(this.documentId(), share.user.id);
      await this.refresh();
    });
  }

  private async refresh(): Promise<void> {
    this.shares.set(await this.api.shares(this.documentId()));
    this.shareCount.emit(this.shares().length);
  }

  private async run(action: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(messageFrom(error));
    } finally {
      this.busy.set(false);
    }
  }
}
