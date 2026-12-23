import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { type CanDeactivateFn, Router, RouterLink } from '@angular/router';
import type { JSONContent } from '@tiptap/core';
import { DocumentsService } from '../core/documents.service';
import { messageFrom } from '../core/errors';
import type { DocumentDetail } from '../core/models';
import { Autosave } from './autosave';
import { RichText } from './rich-text';
import { ShareDialog } from './share-dialog';
import { Icon } from '../shared/icon';

const MAX_TITLE = 200;

@Component({
  selector: 'app-editor-page',
  imports: [RouterLink, RichText, ShareDialog, Icon],
  host: {
    class: 'block min-h-dvh',
    '(window:beforeunload)': 'warnIfUnsaved($event)',
    '(window:focus)': 'checkForNewerVersion()',
    '(document:visibilitychange)': 'saveWhenHidden()',
    '(window:keydown.control.s)': 'saveNow($event)',
    '(window:keydown.meta.s)': 'saveNow($event)',
  },
  template: `
    <header class="flex items-center gap-2 border-b border-line bg-white px-3 py-2.5 md:gap-3 md:px-4">
      <a routerLink="/" class="icon-btn" title="Back to documents" aria-label="Back to documents">
        <svg icon="arrow-left" size="18"></svg>
      </a>
      @if (document(); as doc) {
        <div class="min-w-0 flex-1">
          @if (canEdit()) {
            <input #title class="-ml-1.5 w-full max-w-xl truncate rounded border border-transparent px-1.5 text-base font-semibold hover:border-line"
              aria-label="Document name" [maxLength]="maxTitle" [value]="doc.title"
              (blur)="rename(title)" (keydown.enter)="title.blur()" (keydown.escape)="title.value = doc.title; title.blur()" />
          } @else {
            <h1 class="truncate text-base font-semibold">{{ doc.title }}</h1>
          }
          <p class="truncate text-xs text-muted">
            @if (doc.access === 'owner') {
              {{ doc.shareCount ? 'Owned by you · Shared with ' + doc.shareCount : 'Owned by you · Private' }}
            } @else {
              Owned by {{ doc.owner.name }} · {{ doc.access === 'editor' ? 'You can edit' : 'View only' }}
            }
          </p>
        </div>
        @if (canEdit()) {
          <span class="flex shrink-0 items-center gap-1.5 text-muted" role="status">
            @switch (autosave()?.state()) {
              @case ('saved') { <svg icon="check" size="16" class="text-accent"></svg> Saved }
              @case ('saving') { <svg icon="loader-circle" size="16" class="animate-spin"></svg> Saving… }
              @case ('unsaved') { <span class="max-sm:sr-only">Unsaved changes</span><span class="size-2 rounded-full bg-muted sm:hidden"></span> }
              @default { <svg icon="cloud-off" size="16" class="text-danger"></svg> <span class="text-danger">Not saved</span> }
            }
          </span>
        }
        @if (doc.access === 'owner') {
          <button type="button" class="btn" (click)="shareDialog.open()">
            <svg icon="user-plus" size="16"></svg> Share
          </button>
          <app-share-dialog #shareDialog [documentId]="doc.id" [title]="doc.title" [owner]="doc.owner"
            (shareCount)="patch({ shareCount: $event })" />
        }
      }
    </header>

    @if (renameError()) {
      <p class="notice m-3" role="alert">{{ renameError() }}</p>
    }
    @switch (autosave()?.state()) {
      @case ('offline') {
        <div class="notice m-3 flex flex-wrap items-center gap-3" role="alert">
          <span class="mr-auto">{{ autosave()?.error() }} Your changes are still here and will be retried.</span>
          <button type="button" class="btn" (click)="autosave()?.retry()">Retry now</button>
        </div>
      }
      @case ('conflict') {
        <div class="notice m-3 flex flex-wrap items-center gap-3" role="alert">
          <span class="mr-auto">{{ autosave()?.error() }} Your latest changes are not saved.</span>
          <button type="button" class="btn" (click)="keepAsCopy()">Keep mine as a copy</button>
          <button type="button" class="btn" (click)="discardAndReload()">Load latest version</button>
        </div>
      }
      @case ('refused') {
        <div class="notice m-3 flex flex-wrap items-center gap-3" role="alert">
          <span class="mr-auto">{{ autosave()?.error() }}</span>
          <button type="button" class="btn" (click)="keepAsCopy()">Keep mine as a copy</button>
          <button type="button" class="btn" (click)="autosave()?.retry()">Retry</button>
        </div>
      }
    }

    @if (document(); as doc) {
      <app-rich-text [content]="doc.content" [editable]="canEdit()" (changed)="autosave()?.changed()" />
    } @else if (loadError()) {
      <div class="mx-auto mt-16 max-w-md px-4 text-center">
        <p>{{ loadError() }}</p>
        <div class="mt-4 flex justify-center gap-2">
          <a routerLink="/" class="btn">Back to documents</a>
          <button type="button" class="btn" (click)="load(id())">Try again</button>
        </div>
      </div>
    } @else {
      <p class="mt-16 text-center text-muted" role="status">Opening document…</p>
    }
  `,
})
export class EditorPage {
  /** Comes from the route. */
  readonly id = input.required<string>();

  private readonly api = inject(DocumentsService);
  private readonly router = inject(Router);
  private readonly pageTitle = inject(Title);
  private readonly richText = viewChild(RichText);

  protected readonly maxTitle = MAX_TITLE;
  protected readonly document = signal<DocumentDetail | null>(null);
  protected readonly autosave = signal<Autosave | null>(null);
  protected readonly loadError = signal('');
  protected readonly renameError = signal('');
  protected readonly canEdit = computed(() => {
    const access = this.document()?.access;
    return access === 'owner' || access === 'editor';
  });

  constructor() {
    effect((onCleanup) => {
      const id = this.id();
      untracked(() => void this.load(id));
      onCleanup(() => this.autosave()?.dispose());
    });
    effect(() => {
      const title = this.document()?.title;
      if (title) this.pageTitle.setTitle(`${title} · Ajaia Docs`);
    });
  }

  protected async load(id: string): Promise<void> {
    this.autosave()?.dispose();
    this.autosave.set(null);
    this.document.set(null); // removes the old editor, so the new content gets a fresh one
    this.loadError.set('');
    this.renameError.set('');
    try {
      const doc = await this.api.get(id);
      if (id !== this.id()) return; // another document was opened meanwhile
      this.autosave.set(new Autosave(doc.version, () => this.currentContent(), (content, base) => this.save(id, content, base)));
      this.document.set(doc);
    } catch (error) {
      if (id === this.id()) this.loadError.set(messageFrom(error));
    }
  }

  private currentContent(): JSONContent {
    return this.richText()!.editor()!.getJSON();
  }

  private async save(id: string, content: JSONContent, baseVersion: number): Promise<{ version: number }> {
    try {
      return await this.api.saveContent(id, content, baseVersion);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409) {
        // If an earlier save worked but its reply got lost, the "conflict" is with ourselves.
        const latest = await this.api.get(id).catch(() => null);
        const schema = this.richText()?.editor()?.schema;
        if (latest && schema?.nodeFromJSON(latest.content).eq(schema.nodeFromJSON(content))) return latest;
      }
      throw error;
    }
  }

  protected async rename(input: HTMLInputElement): Promise<void> {
    const doc = this.document();
    const title = input.value.trim();
    if (!doc || title === doc.title) return;
    if (!title) {
      input.value = doc.title;
      return;
    }
    this.renameError.set('');
    try {
      await this.api.rename(doc.id, title);
      this.patch({ title });
    } catch (error) {
      input.value = doc.title;
      this.renameError.set(`The name wasn't changed. ${messageFrom(error)}`);
    }
  }

  protected patch(change: Partial<DocumentDetail>): void {
    this.document.update((doc) => doc && { ...doc, ...change });
  }

  protected async keepAsCopy(): Promise<void> {
    const suffix = ' (my copy)';
    const title = (this.document()?.title ?? '').slice(0, MAX_TITLE - suffix.length) + suffix;
    try {
      const copy = await this.api.create(title, this.currentContent());
      this.autosave()?.dispose();
      await this.router.navigate(['/documents', copy.id]);
    } catch (error) {
      this.renameError.set(`The copy wasn't saved. ${messageFrom(error)}`);
    }
  }

  protected discardAndReload(): void {
    void this.load(this.id());
  }

  /** Picks up other people's changes when the user comes back to this tab. */
  protected async checkForNewerVersion(): Promise<void> {
    const doc = this.document();
    const autosave = this.autosave();
    if (!doc || !autosave || autosave.hasUnsavedChanges) return;
    const latest = await this.api.get(doc.id).catch((error: unknown) => {
      return error instanceof HttpErrorResponse && error.status === 404 ? ('gone' as const) : null;
    });
    // The user may have started typing, or opened something else, while this was loading.
    if (!latest || autosave !== this.autosave() || autosave.hasUnsavedChanges) return;
    if (latest === 'gone' || latest.version > autosave.currentVersion || latest.access !== doc.access) {
      await this.load(doc.id);
    } else {
      this.patch({ title: latest.title, shareCount: latest.shareCount });
    }
  }

  protected saveWhenHidden(): void {
    if (globalThis.document.visibilityState === 'hidden') void this.autosave()?.flush();
  }

  protected saveNow(event: Event): void {
    event.preventDefault();
    void this.autosave()?.flush();
  }

  protected warnIfUnsaved(event: BeforeUnloadEvent): void {
    if (this.autosave()?.hasUnsavedChanges) event.preventDefault();
  }

  /** Saves before leaving, and asks first if that isn't possible. */
  async canLeave(): Promise<boolean> {
    const autosave = this.autosave();
    if (!autosave || (await autosave.flush())) return true;
    return confirm("Your latest changes couldn't be saved. Leave and lose them?");
  }
}

export const saveBeforeLeaving: CanDeactivateFn<EditorPage> = (page) => page.canLeave();
