// Browser APIs that jsdom doesn't implement but Angular and spartan/ui call.
Element.prototype.scrollIntoView ??= () => undefined;
window.scrollTo = () => undefined;
window.matchMedia ??= (media: string) =>
  Object.assign(new EventTarget(), {
    media,
    matches: false,
    // Deprecated, but the CDK still uses them.
    addListener: () => undefined,
    removeListener: () => undefined,
  }) as unknown as MediaQueryList;
