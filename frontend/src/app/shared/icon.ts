import { Component, computed, input } from '@angular/core';
import ArrowLeft from 'lucide/dist/esm/icons/arrow-left.mjs';
import Bold from 'lucide/dist/esm/icons/letter-b.mjs';
import Check from 'lucide/dist/esm/icons/check.mjs';
import Clock from 'lucide/dist/esm/icons/clock.mjs';
import CloudOff from 'lucide/dist/esm/icons/cloud-off.mjs';
import FileText from 'lucide/dist/esm/icons/file-text.mjs';
import Italic from 'lucide/dist/esm/icons/italic.mjs';
import List from 'lucide/dist/esm/icons/list.mjs';
import ListOrdered from 'lucide/dist/esm/icons/list-ordered.mjs';
import LoaderCircle from 'lucide/dist/esm/icons/loader-circle.mjs';
import LogOut from 'lucide/dist/esm/icons/log-out.mjs';
import Plus from 'lucide/dist/esm/icons/plus.mjs';
import Redo2 from 'lucide/dist/esm/icons/redo-2.mjs';
import Search from 'lucide/dist/esm/icons/search.mjs';
import Strikethrough from 'lucide/dist/esm/icons/strikethrough.mjs';
import TextAlignCenter from 'lucide/dist/esm/icons/text-align-center.mjs';
import TextAlignEnd from 'lucide/dist/esm/icons/text-align-end.mjs';
import TextAlignStart from 'lucide/dist/esm/icons/text-align-start.mjs';
import TextQuote from 'lucide/dist/esm/icons/text-quote.mjs';
import Trash from 'lucide/dist/esm/icons/trash.mjs';
import Underline from 'lucide/dist/esm/icons/underline.mjs';
import Undo2 from 'lucide/dist/esm/icons/undo-2.mjs';
import Upload from 'lucide/dist/esm/icons/upload.mjs';
import UserPlus from 'lucide/dist/esm/icons/user-plus.mjs';
import Users from 'lucide/dist/esm/icons/users.mjs';
import X from 'lucide/dist/esm/icons/x.mjs';

// Imported one by one: Lucide's Angular package is a single 19 MB file that the
// production build can't process.
const ICONS = {
  'arrow-left': ArrowLeft,
  bold: Bold,
  check: Check,
  clock: Clock,
  'cloud-off': CloudOff,
  'file-text': FileText,
  italic: Italic,
  list: List,
  'list-ordered': ListOrdered,
  'loader-circle': LoaderCircle,
  'log-out': LogOut,
  plus: Plus,
  'redo-2': Redo2,
  search: Search,
  strikethrough: Strikethrough,
  'text-align-center': TextAlignCenter,
  'text-align-end': TextAlignEnd,
  'text-align-start': TextAlignStart,
  'text-quote': TextQuote,
  trash: Trash,
  underline: Underline,
  'undo-2': Undo2,
  upload: Upload,
  'user-plus': UserPlus,
  users: Users,
  x: X,
};

export type IconName = keyof typeof ICONS;

/** `<svg icon="bold" size="16">`. Decorative: the button or text around it carries the label. */
@Component({
  selector: 'svg[icon]',
  template: `
    @for (shape of shapes(); track $index) {
      @switch (shape.tag) {
        @case ('path') { <svg:path [attr.d]="shape.attrs['d']" /> }
        @case ('circle') { <svg:circle [attr.cx]="shape.attrs['cx']" [attr.cy]="shape.attrs['cy']" [attr.r]="shape.attrs['r']" /> }
        @case ('line') { <svg:line [attr.x1]="shape.attrs['x1']" [attr.x2]="shape.attrs['x2']" [attr.y1]="shape.attrs['y1']" [attr.y2]="shape.attrs['y2']" /> }
      }
    }
  `,
  host: {
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    'stroke-width': '2',
    'stroke-linecap': 'round',
    'stroke-linejoin': 'round',
    'aria-hidden': 'true',
    class: 'shrink-0',
    '[attr.width]': 'size()',
    '[attr.height]': 'size()',
  },
})
export class Icon {
  readonly icon = input.required<IconName>();
  readonly size = input<string | number>(16);
  protected readonly shapes = computed(() => ICONS[this.icon()].map(([tag, attrs]) => ({ tag, attrs })));
}
