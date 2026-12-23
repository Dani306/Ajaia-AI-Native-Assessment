import { afterNextRender, Component, DestroyRef, type ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { Editor, type JSONContent } from '@tiptap/core';
import { extensions } from './extensions';
import { Toolbar } from './toolbar';

/** Wraps TipTap, which has no official Angular package. Recreate it to load other content. */
@Component({
  selector: 'app-rich-text',
  imports: [Toolbar],
  template: `
    @if (editable() && editor(); as current) {
      <app-toolbar class="sticky top-0 z-10 block border-b border-line bg-white" [editor]="current" />
    }
    <div class="px-3 py-4 md:py-8">
      <div #host class="page mx-auto max-w-3xl rounded-lg border border-line bg-white"></div>
    </div>
  `,
})
export class RichText {
  readonly content = input.required<JSONContent>();
  readonly editable = input.required<boolean>();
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
          autofocus: this.editable() ? 'start' : false,
          editorProps: { attributes: { 'aria-label': 'Document text', class: 'document' } },
          onUpdate: () => this.changed.emit(),
        }),
      );
    });
    inject(DestroyRef).onDestroy(() => this.editor()?.destroy());
  }
}
