import { TextAlign } from '@tiptap/extension-text-align';
import { StarterKit } from '@tiptap/starter-kit';

/**
 * The document format. The API accepts exactly these node and mark types, so change
 * DocumentContent.cs whenever this list changes.
 */
export const extensions = [
  StarterKit.configure({
    heading: { levels: [1, 2, 3] },
    link: false,
    // Would add an empty paragraph, and so trigger a save, just by clicking into a document.
    trailingNode: false,
  }),
  TextAlign.configure({ types: ['heading', 'paragraph'] }),
];
