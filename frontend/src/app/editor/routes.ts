import type { Routes } from '@angular/router';
import { EditorPage, saveBeforeLeaving } from './editor-page';

export default [{ path: '', component: EditorPage, canDeactivate: [saveBeforeLeaving] }] satisfies Routes;
