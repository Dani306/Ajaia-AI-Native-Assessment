import { Component, computed, effect, input, signal } from '@angular/core';
import type { Editor } from '@tiptap/core';
import { Icon } from '../shared/icon';

const HEADINGS = [1, 2, 3] as const;

@Component({
  selector: 'app-toolbar',
  imports: [Icon],
  host: { role: 'toolbar', 'aria-label': 'Formatting' },
  template: `
    <!-- Keeps the text selection when a button is pressed. -->
    <div class="mx-auto flex max-w-4xl items-center gap-0.5 overflow-x-auto px-3 py-1.5" (mousedown)="keepSelection($event)">
      <button type="button" class="icon-btn" title="Undo (Ctrl+Z)" aria-label="Undo" [disabled]="!state().canUndo"
        (click)="run().undo().run()"><svg icon="undo-2" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Redo (Ctrl+Shift+Z)" aria-label="Redo" [disabled]="!state().canRedo"
        (click)="run().redo().run()"><svg icon="redo-2" size="16"></svg></button>
      <span [class]="divider"></span>

      <select class="h-8 shrink-0 rounded-md bg-transparent px-2 font-medium hover:bg-canvas" aria-label="Text style"
        [value]="state().block" (change)="setBlock($any($event.target).value)">
        <option value="0">Paragraph</option>
        <option value="1">Heading 1</option>
        <option value="2">Heading 2</option>
        <option value="3">Heading 3</option>
      </select>
      <span [class]="divider"></span>

      <button type="button" class="icon-btn" title="Bold (Ctrl+B)" aria-label="Bold" [class]="on(state().bold)"
        [attr.aria-pressed]="state().bold" (click)="run().toggleBold().run()"><svg icon="bold" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Italic (Ctrl+I)" aria-label="Italic" [class]="on(state().italic)"
        [attr.aria-pressed]="state().italic" (click)="run().toggleItalic().run()"><svg icon="italic" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Underline (Ctrl+U)" aria-label="Underline" [class]="on(state().underline)"
        [attr.aria-pressed]="state().underline" (click)="run().toggleUnderline().run()"><svg icon="underline" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Strikethrough" aria-label="Strikethrough" [class]="on(state().strike)"
        [attr.aria-pressed]="state().strike" (click)="run().toggleStrike().run()"><svg icon="strikethrough" size="16"></svg></button>
      <span [class]="divider"></span>

      <button type="button" class="icon-btn" title="Bulleted list" aria-label="Bulleted list" [class]="on(state().bulletList)"
        [attr.aria-pressed]="state().bulletList" (click)="run().toggleBulletList().run()"><svg icon="list" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Numbered list" aria-label="Numbered list" [class]="on(state().orderedList)"
        [attr.aria-pressed]="state().orderedList" (click)="run().toggleOrderedList().run()"><svg icon="list-ordered" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Quote" aria-label="Quote" [class]="on(state().blockquote)"
        [attr.aria-pressed]="state().blockquote" (click)="run().toggleBlockquote().run()"><svg icon="text-quote" size="16"></svg></button>
      <span [class]="divider"></span>

      <button type="button" class="icon-btn" title="Align left" aria-label="Align left" [class]="on(state().align === 'left')"
        [attr.aria-pressed]="state().align === 'left'" (click)="run().unsetTextAlign().run()"><svg icon="text-align-start" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Align center" aria-label="Align center" [class]="on(state().align === 'center')"
        [attr.aria-pressed]="state().align === 'center'" (click)="run().setTextAlign('center').run()"><svg icon="text-align-center" size="16"></svg></button>
      <button type="button" class="icon-btn" title="Align right" aria-label="Align right" [class]="on(state().align === 'right')"
        [attr.aria-pressed]="state().align === 'right'" (click)="run().setTextAlign('right').run()"><svg icon="text-align-end" size="16"></svg></button>
    </div>
  `,
})
export class Toolbar {
  readonly editor = input.required<Editor>();
  protected readonly divider = 'mx-1 h-5 w-px shrink-0 bg-line';

  /** TipTap isn't signal-based, so this makes the buttons follow the cursor. */
  private readonly transactions = signal(0);

  protected readonly state = computed(() => {
    this.transactions();
    const editor = this.editor();
    return {
      bold: editor.isActive('bold'),
      italic: editor.isActive('italic'),
      underline: editor.isActive('underline'),
      strike: editor.isActive('strike'),
      bulletList: editor.isActive('bulletList'),
      orderedList: editor.isActive('orderedList'),
      blockquote: editor.isActive('blockquote'),
      block: String(HEADINGS.find((level) => editor.isActive('heading', { level })) ?? 0),
      align: ['center', 'right'].find((textAlign) => editor.isActive({ textAlign })) ?? 'left',
      canUndo: editor.can().undo(),
      canRedo: editor.can().redo(),
    };
  });

  constructor() {
    effect((onCleanup) => {
      const editor = this.editor();
      const update = () => this.transactions.update((n) => n + 1);
      editor.on('transaction', update);
      onCleanup(() => editor.off('transaction', update));
    });
  }

  protected run() {
    return this.editor().chain().focus();
  }

  protected setBlock(value: string): void {
    const level = HEADINGS.find((l) => String(l) === value);
    if (level) this.run().setHeading({ level }).run();
    else this.run().setParagraph().run();
  }

  protected on(active: boolean): string {
    return active ? 'icon-btn bg-accent-soft! text-accent-dark!' : 'icon-btn';
  }

  protected keepSelection(event: MouseEvent): void {
    if (!(event.target instanceof HTMLSelectElement)) event.preventDefault();
  }
}
