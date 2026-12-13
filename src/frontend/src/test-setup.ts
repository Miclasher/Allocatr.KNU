// Browser APIs that jsdom doesn't implement but spartan/ui calls.
Element.prototype.scrollIntoView ??= () => undefined;
window.matchMedia ??= (media: string) =>
  Object.assign(new EventTarget(), { media, matches: false }) as MediaQueryList;
