// Moves the user to something a click has just opened: scrolls it to the middle of the screen
// and focuses it. It waits a moment, so the element may appear in the same step.
export function focusElement(id: string): void {
  setTimeout(() => {
    const element = document.getElementById(id);
    element?.scrollIntoView({ block: 'center' });
    element?.focus({ preventScroll: true });
  });
}
