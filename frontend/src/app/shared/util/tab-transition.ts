import { ApplicationRef, Injectable, inject } from '@angular/core';

// Switches tabs that stay on one page (no navigation) inside a view transition, so the open
// tab's pill slides to the new tab the same way it does between the Payment pages. The page
// calls run() from the tab's click with the change to make, e.g. () => this.tab.set('quizzes').
// Browsers without view transitions, and users who ask for less motion, switch at once.
@Injectable({ providedIn: 'root' })
export class TabTransition {
  private readonly appRef = inject(ApplicationRef);

  run(change: () => void): void {
    const still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (!('startViewTransition' in document) || still) {
      change();
      return;
    }

    // The browser pictures the new page as soon as the callback returns, so the change is
    // drawn right away with tick() instead of waiting for Angular's next render.
    document.startViewTransition(() => {
      change();
      this.appRef.tick();
    });
  }
}
