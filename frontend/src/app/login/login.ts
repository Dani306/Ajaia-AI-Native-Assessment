import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { messageFrom } from '../core/errors';
import { Avatar } from '../shared/avatar';

/** Public demo accounts, also listed in the README. */
const DEMO_ACCOUNTS = [
  { name: 'Alex Morgan', email: 'alex@ajaia.demo' },
  { name: 'Sarah Chen', email: 'sarah@ajaia.demo' },
  { name: 'James Wilson', email: 'james@ajaia.demo' },
];
const DEMO_PASSWORD = 'Demo@123';

@Component({
  selector: 'app-login',
  imports: [FormsModule, Avatar],
  template: `
    <main class="flex min-h-dvh items-center justify-center p-4">
      <div class="w-full max-w-sm">
        <div class="mb-6 flex items-center gap-2.5">
          <img src="favicon.svg" alt="" class="size-8" />
          <span class="text-lg font-semibold">Ajaia Docs</span>
        </div>
        <div class="rounded-lg border border-line bg-white p-6">
          <h1 class="text-xl font-semibold">Sign in</h1>
          <form class="mt-5 space-y-4" (ngSubmit)="submit()">
            <label class="block">
              <span class="mb-1 block font-medium">Email</span>
              <input class="field" type="email" name="email" autocomplete="username" required
                [(ngModel)]="email" />
            </label>
            <label class="block">
              <span class="mb-1 block font-medium">Password</span>
              <input class="field" type="password" name="password" autocomplete="current-password" required
                [(ngModel)]="password" />
            </label>
            @if (error()) {
              <p class="notice" role="alert">{{ error() }}</p>
            }
            <button class="btn btn-primary w-full" [disabled]="busy() || !email() || !password()">
              {{ busy() ? 'Signing in…' : 'Sign in' }}
            </button>
          </form>
        </div>
        <section class="mt-6" aria-labelledby="demo-heading">
          <h2 id="demo-heading" class="mb-2 text-muted">Demo accounts: choose one to fill in the form</h2>
          <ul class="divide-y divide-line overflow-hidden rounded-lg border border-line bg-white">
            @for (account of demoAccounts; track account.email) {
              <li>
                <button type="button" (click)="fill(account.email)"
                  class="flex w-full items-center gap-3 px-3 py-2.5 text-left -outline-offset-2 hover:bg-canvas">
                  <app-avatar [name]="account.name" />
                  <span>
                    <span class="block font-medium">{{ account.name }}</span>
                    <span class="block text-muted">{{ account.email }}</span>
                  </span>
                </button>
              </li>
            }
          </ul>
        </section>
      </div>
    </main>
  `,
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly demoAccounts = DEMO_ACCOUNTS;
  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected fill(email: string): void {
    this.email.set(email);
    this.password.set(DEMO_PASSWORD);
    this.error.set('');
  }

  protected async submit(): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.login(this.email().trim(), this.password());
      const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/';
      // Only paths inside this app, so a crafted link can't send people elsewhere.
      await this.router.navigateByUrl(/^\/(?!\/)/.test(returnUrl) ? returnUrl : '/');
    } catch (error) {
      this.error.set(messageFrom(error));
    } finally {
      this.busy.set(false);
    }
  }
}
