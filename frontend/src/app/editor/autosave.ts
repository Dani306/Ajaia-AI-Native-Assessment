import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import type { JSONContent } from '@tiptap/core';
import { messageFrom } from '../core/errors';

export type SaveState =
  | 'saved'
  | 'unsaved'
  | 'saving'
  | 'offline' // temporary problem, retried automatically
  | 'conflict' // someone else saved first
  | 'refused'; // the server won't accept it, e.g. access was removed

const DELAY_MS = 1000;
const RETRY_MS = 5000;

/**
 * Saves a document shortly after typing stops.
 *
 * Only one save runs at a time, and each one starts from the version the previous one
 * returned. A slow response therefore can't overwrite newer text, and edits made during
 * a save are picked up by the next one.
 */
export class Autosave {
  readonly state = signal<SaveState>('saved');
  readonly error = signal('');

  private revision = 0;
  private savedRevision = 0;
  private timer: ReturnType<typeof setTimeout> | undefined;
  private running: Promise<void> | undefined;

  constructor(
    private version: number,
    private readonly read: () => JSONContent,
    private readonly save: (content: JSONContent, baseVersion: number) => Promise<{ version: number }>,
  ) {}

  get currentVersion(): number {
    return this.version;
  }

  get hasUnsavedChanges(): boolean {
    return this.revision !== this.savedRevision;
  }

  /** Call on every edit. */
  changed(): void {
    this.revision++;
    if (this.isBlocked()) return; // needs a decision from the user first
    if (this.state() !== 'saving') this.state.set('unsaved');
    this.schedule(DELAY_MS);
  }

  /** Saves now. Resolves to true if nothing is left unsaved. */
  async flush(): Promise<boolean> {
    this.cancel();
    while (this.hasUnsavedChanges && !this.isBlocked()) {
      await (this.running ??= this.saveOnce().finally(() => (this.running = undefined)));
      if (this.state() === 'offline') break;
    }
    return !this.hasUnsavedChanges;
  }

  /** Tries again after the server refused a save. */
  retry(): Promise<boolean> {
    if (this.state() === 'refused') this.state.set('unsaved');
    return this.flush();
  }

  /** Stops timers. Unsaved edits are dropped, so call flush() first to keep them. */
  dispose(): void {
    this.cancel();
    this.savedRevision = this.revision;
  }

  private async saveOnce(): Promise<void> {
    const revision = this.revision;
    this.state.set('saving');
    try {
      const { version } = await this.save(this.read(), this.version);
      this.version = version;
      this.savedRevision = Math.max(this.savedRevision, revision);
      this.error.set('');
      this.state.set(this.hasUnsavedChanges ? 'unsaved' : 'saved');
    } catch (error) {
      this.error.set(messageFrom(error));
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      if (status === 409) this.state.set('conflict');
      else if (status >= 400 && status < 500 && status !== 401 && status !== 429) this.state.set('refused');
      else {
        this.state.set('offline');
        if (this.hasUnsavedChanges) this.schedule(RETRY_MS);
      }
    }
  }

  private isBlocked(): boolean {
    return this.state() === 'conflict' || this.state() === 'refused';
  }

  private schedule(delay: number): void {
    this.cancel();
    this.timer = setTimeout(() => void this.flush(), delay);
  }

  private cancel(): void {
    clearTimeout(this.timer);
  }
}
