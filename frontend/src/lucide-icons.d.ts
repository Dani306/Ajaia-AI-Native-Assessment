/** Lucide ships types only for its main entry point, not for single icons. */
declare module 'lucide/dist/esm/icons/*.mjs' {
  const icon: [tag: string, attrs: Record<string, string | number>][];
  export default icon;
}
