import { afterNextRender, Component, DestroyRef, type ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { Editor, type JSONContent } from '@tiptap/core';
import { extensions } from './extensions';
import { Toolbar } from './toolbar';

/** Wraps TipTap, which has no official Angular package. Recreate it to load other content. */
@Component({
  selector: 'app-rich-text',
  imports: [Toolbar],
  host: { class: 'flex min-h-0 flex-1 flex-col print:block' },
  template: `
    @if (editable() && editor(); as current) {
      <app-toolbar class="shrink-0 border-b border-line bg-white print:hidden" [editor]="current" />
    }
    <!-- Only the document scrolls, so the save status and any warning always stay in view. -->
    <div class="min-h-0 flex-1 overflow-y-auto px-3 py-4 md:py-8 print:overflow-visible print:p-0">
      <div #host class="mx-auto max-w-3xl rounded-lg border border-line bg-white print:border-0"></div>
    </div>
  `,
})
export class RichText {
  readonly content = input.required<JSONContent>();
  readonly editable = input.required<boolean>();
  /** Whether to place the cursor in the text straight away. */
  readonly focusText = input(true);
  readonly changed = output<void>();
  readonly editor = signal<Editor | null>(null);
  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');

  constructor() {
    afterNextRender(() => {
      this.editor.set(
        new Editor({
          element: this.host().nativeElement,
          extensions,
          content: this.content(),
          editable: this.editable(),
          autofocus: this.editable() && this.focusText() ? 'start' : false,
          editorProps: { attributes: { 'aria-label': 'Document text', class: 'document' } },
          onUpdate: () => this.changed.emit(),
        }),
      );
    });
    inject(DestroyRef).onDestroy(() => this.editor()?.destroy());
  }
}
