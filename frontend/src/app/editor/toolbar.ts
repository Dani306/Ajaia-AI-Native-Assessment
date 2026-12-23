import { Component, computed, effect, input, signal } from '@angular/core';
import type { ChainedCommands, Editor } from '@tiptap/core';
import { Icon, type IconName } from '../shared/icon';

const HEADINGS = [1, 2, 3] as const;

const isMac = /Mac|iPhone|iPad/.test(navigator.userAgent);
const keys = (combination: string) =>
  isMac ? combination.replace('Ctrl+', '⌘').replace('Shift+', '⇧') : combination;

interface Action {
  label: string;
  icon: IconName;
  shortcut: string;
  isOn: (editor: Editor) => boolean;
  run: (chain: ChainedCommands) => ChainedCommands;
}

/** The shortcuts are TipTap's own; they are listed here only to show them. */
const GROUPS: Action[][] = [
  [
    { label: 'Bold', icon: 'bold', shortcut: 'Ctrl+B', isOn: (e) => e.isActive('bold'), run: (c) => c.toggleBold() },
    { label: 'Italic', icon: 'italic', shortcut: 'Ctrl+I', isOn: (e) => e.isActive('italic'), run: (c) => c.toggleItalic() },
    { label: 'Underline', icon: 'underline', shortcut: 'Ctrl+U', isOn: (e) => e.isActive('underline'), run: (c) => c.toggleUnderline() },
    { label: 'Strikethrough', icon: 'strikethrough', shortcut: 'Ctrl+Shift+S', isOn: (e) => e.isActive('strike'), run: (c) => c.toggleStrike() },
  ],
  [
    { label: 'Bulleted list', icon: 'list', shortcut: 'Ctrl+Shift+8', isOn: (e) => e.isActive('bulletList'), run: (c) => c.toggleBulletList() },
    { label: 'Numbered list', icon: 'list-ordered', shortcut: 'Ctrl+Shift+7', isOn: (e) => e.isActive('orderedList'), run: (c) => c.toggleOrderedList() },
    { label: 'Quote', icon: 'text-quote', shortcut: 'Ctrl+Shift+B', isOn: (e) => e.isActive('blockquote'), run: (c) => c.toggleBlockquote() },
  ],
  [
    { label: 'Align left', icon: 'text-align-start', shortcut: 'Ctrl+Shift+L', isOn: (e) => alignment(e) === 'left', run: (c) => c.unsetTextAlign() },
    { label: 'Align center', icon: 'text-align-center', shortcut: 'Ctrl+Shift+E', isOn: (e) => alignment(e) === 'center', run: (c) => c.setTextAlign('center') },
    { label: 'Align right', icon: 'text-align-end', shortcut: 'Ctrl+Shift+R', isOn: (e) => alignment(e) === 'right', run: (c) => c.setTextAlign('right') },
  ],
];

function alignment(editor: Editor): string {
  return ['center', 'right'].find((textAlign) => editor.isActive({ textAlign })) ?? 'left';
}

@Component({
  selector: 'app-toolbar',
  imports: [Icon],
  host: { role: 'toolbar', 'aria-label': 'Formatting' },
  template: `
    <!-- Wraps on narrow screens, so no tool is hidden. Pressing a button keeps the text selection. -->
    <div class="mx-auto flex max-w-3xl flex-wrap items-center gap-x-1 px-2 py-1.5 sm:gap-x-2 sm:px-3" (mousedown)="keepSelection($event)">
      <div class="flex">
        <button type="button" class="icon-btn" [title]="undoTitle" aria-label="Undo" [disabled]="!state().canUndo"
          (click)="chain().undo().run()"><svg icon="undo-2" size="16"></svg></button>
        <button type="button" class="icon-btn" [title]="redoTitle" aria-label="Redo" [disabled]="!state().canRedo"
          (click)="chain().redo().run()"><svg icon="redo-2" size="16"></svg></button>
      </div>
      <select class="h-8 rounded-md bg-transparent px-1.5 font-medium hover:bg-canvas sm:border-l sm:border-line" aria-label="Text style"
        [value]="state().block" (change)="setBlock($any($event.target).value)">
        <option value="0">Paragraph</option>
        <option value="1">Heading 1</option>
        <option value="2">Heading 2</option>
        <option value="3">Heading 3</option>
      </select>
      @for (group of state().groups; track $index) {
        <div class="flex gap-0.5 sm:border-l sm:border-line sm:pl-2">
          @for (action of group; track action.label) {
            <button type="button" [class]="action.on ? 'icon-btn bg-accent-soft! text-accent-dark!' : 'icon-btn'"
              [title]="action.title" [attr.aria-label]="action.label" [attr.aria-pressed]="action.on"
              (click)="action.run(chain()).run()"><svg [icon]="action.icon" size="16"></svg></button>
          }
        </div>
      }
    </div>
  `,
})
export class Toolbar {
  readonly editor = input.required<Editor>();
  protected readonly undoTitle = `Undo (${keys('Ctrl+Z')})`;
  protected readonly redoTitle = `Redo (${keys('Ctrl+Shift+Z')})`;

  /** TipTap isn't signal-based, so this makes the buttons follow the cursor. */
  private readonly transactions = signal(0);

  protected readonly state = computed(() => {
    this.transactions();
    const editor = this.editor();
    return {
      groups: GROUPS.map((group) =>
        group.map((action) => ({
          ...action,
          on: action.isOn(editor),
          title: `${action.label} (${keys(action.shortcut)})`,
        })),
      ),
      block: String(HEADINGS.find((level) => editor.isActive('heading', { level })) ?? 0),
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

  protected chain(): ChainedCommands {
    return this.editor().chain().focus();
  }

  protected setBlock(value: string): void {
    const level = HEADINGS.find((l) => String(l) === value);
    if (level) this.chain().setHeading({ level }).run();
    else this.chain().setParagraph().run();
  }

  protected keepSelection(event: MouseEvent): void {
    if (!(event.target instanceof HTMLSelectElement)) event.preventDefault();
  }
}
