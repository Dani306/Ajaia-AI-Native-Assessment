import { Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-avatar',
  template: `{{ initials() }}`,
  host: {
    class:
      'inline-flex size-8 shrink-0 items-center justify-center rounded-full bg-accent-soft text-xs font-semibold text-accent-dark',
    'aria-hidden': 'true',
  },
})
export class Avatar {
  readonly name = input.required<string>();
  protected readonly initials = computed(() =>
    this.name()
      .split(' ')
      .map((part) => part[0])
      .slice(0, 2)
      .join(''),
  );
}
