import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { User } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly currentUser = signal<User | null>(null);
  readonly user = this.currentUser.asReadonly();

  /** Asks the server who is signed in; the session cookie isn't readable from scripts. */
  async restore(): Promise<User | null> {
    if (this.currentUser()) return this.currentUser();
    try {
      this.currentUser.set(await firstValueFrom(this.http.get<User>('/api/auth/me')));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === 401)) throw error;
    }
    return this.currentUser();
  }

  async login(email: string, password: string): Promise<void> {
    this.currentUser.set(
      await firstValueFrom(this.http.post<User>('/api/auth/login', { email, password })),
    );
  }

  async logout(): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/logout', null));
    this.currentUser.set(null);
  }

  sessionExpired(): void {
    this.currentUser.set(null);
  }
}
