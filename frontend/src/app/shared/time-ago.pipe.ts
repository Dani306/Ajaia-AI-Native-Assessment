import { Pipe, type PipeTransform } from '@angular/core';

const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto' });
const date = new Intl.DateTimeFormat('en', { day: 'numeric', month: 'short', year: 'numeric' });

/** "just now", "5 minutes ago", "yesterday", then a plain date after a week. */
@Pipe({ name: 'timeAgo' })
export class TimeAgoPipe implements PipeTransform {
  transform(value: string): string {
    const then = new Date(value);
    const minutes = Math.round((Date.now() - then.getTime()) / 60_000);
    if (minutes < 1) return 'just now';
    if (minutes < 60) return relative.format(-minutes, 'minute');
    if (minutes < 60 * 24) return relative.format(-Math.round(minutes / 60), 'hour');
    if (minutes < 60 * 24 * 7) return relative.format(-Math.round(minutes / 60 / 24), 'day');
    return date.format(then);
  }
}
