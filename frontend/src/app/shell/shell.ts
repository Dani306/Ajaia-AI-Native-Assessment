import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { messageFrom } from '../core/errors';
import { DocumentsStore } from '../dashboard/documents.store';
import { NewDocumentService } from '../dashboard/new-document.service';
import { Avatar } from '../shared/avatar';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Avatar, Icon],
  providers: [DocumentsStore, NewDocumentService],
  template: `
    <div class="md:grid md:min-h-dvh md:grid-cols-[15rem_1fr]">
      <aside class="border-line bg-white max-md:border-b md:sticky md:top-0 md:flex md:h-dvh md:flex-col md:border-r">
        <div class="flex items-center gap-2.5 px-4 py-3 md:py-5">
          <img src="favicon.svg" alt="" class="size-7" />
          <span class="text-base font-semibold">Ajaia Docs</span>
          <button type="button" class="icon-btn ml-auto md:hidden" title="Log out" aria-label="Log out" (click)="logout()">
            <svg icon="log-out" size="18"></svg>
          </button>
        </div>
        <div class="px-3 max-md:hidden">
          <button type="button" class="btn btn-primary w-full" [disabled]="creator.busy()" (click)="creator.create()">
            <svg icon="plus" size="16"></svg>
            {{ creator.busy() === 'creating' ? 'Creating…' : 'New document' }}
          </button>
        </div>
        <nav aria-label="Documents" class="flex gap-1 px-3 pb-2 max-md:[&_svg]:hidden md:mt-4 md:flex-col">
          <a routerLink="/" routerLinkActive="bg-accent-soft! text-accent-dark!" ariaCurrentWhenActive="page"
            [routerLinkActiveOptions]="{ exact: true }" [class]="navLink">
            <svg icon="clock" size="16"></svg> Recent
          </a>
          <a routerLink="/mine" routerLinkActive="bg-accent-soft! text-accent-dark!" ariaCurrentWhenActive="page" [class]="navLink">
            <svg icon="file-text" size="16"></svg> My documents
            <span class="ml-auto pl-2 text-xs max-md:hidden font-normal tabular-nums">{{ store.owned().length || '' }}</span>
          </a>
          <a routerLink="/shared" routerLinkActive="bg-accent-soft! text-accent-dark!" ariaCurrentWhenActive="page" [class]="navLink">
            <svg icon="users" size="16"></svg> Shared with me
            <span class="ml-auto pl-2 text-xs max-md:hidden font-normal tabular-nums">{{ store.shared().length || '' }}</span>
          </a>
        </nav>
        @if (auth.user(); as user) {
          <div class="mt-auto border-t border-line p-3 max-md:hidden">
            <div class="flex items-center gap-2.5 px-1">
              <app-avatar [name]="user.name" />
              <div class="min-w-0">
                <p class="truncate font-medium">{{ user.name }}</p>
                <p class="truncate text-xs text-muted">{{ user.email }}</p>
              </div>
            </div>
            <button type="button" class="mt-2 flex h-9 w-full items-center gap-2 rounded-md px-2 text-muted hover:bg-canvas hover:text-ink"
              (click)="logout()">
              <svg icon="log-out" size="16"></svg> Log out or switch account
            </button>
          </div>
        }
        @if (logoutError()) {
          <p class="notice m-3" role="alert">{{ logoutError() }}</p>
        }
      </aside>
      <main class="min-w-0"><router-outlet /></main>
    </div>
  `,
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly store = inject(DocumentsStore);
  protected readonly creator = inject(NewDocumentService);
  private readonly router = inject(Router);
  protected readonly logoutError = signal('');
  protected readonly navLink =
    'flex h-9 items-center gap-2.5 rounded-md px-2.5 font-medium whitespace-nowrap text-muted md:px-3 hover:bg-canvas hover:text-ink';

  constructor() {
    void this.store.load();
  }

  protected async logout(): Promise<void> {
    try {
      await this.auth.logout();
      await this.router.navigate(['/login']);
    } catch (error) {
      this.logoutError.set(messageFrom(error));
    }
  }
}
