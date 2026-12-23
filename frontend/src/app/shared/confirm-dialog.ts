import { Component, type ElementRef, input, output, viewChild } from '@angular/core';

/** Uses the browser's own <dialog>, which handles focus, Escape and the backdrop. */
@Component({
  selector: 'app-confirm-dialog',
  template: `
    <dialog #dialog class="w-full max-w-sm rounded-lg p-5 shadow-xl" aria-labelledby="confirm-title">
      <h2 id="confirm-title" class="text-base font-semibold">{{ heading() }}</h2>
      <p class="mt-2 break-words text-muted"><ng-content /></p>
      <div class="mt-5 flex justify-end gap-2">
        <button type="button" class="btn" autofocus (click)="dialog.close()">Cancel</button>
        <button type="button" class="btn btn-danger" (click)="dialog.close(); confirmed.emit()">
          {{ action() }}
        </button>
      </div>
    </dialog>
  `,
})
export class ConfirmDialog {
  readonly heading = input.required<string>();
  readonly action = input.required<string>();
  readonly confirmed = output<void>();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  open(): void {
    this.dialog().nativeElement.showModal();
  }
}
