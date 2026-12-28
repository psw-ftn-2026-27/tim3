import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Account } from './core/auth/account';
import { ConfirmEmailBar } from './core/auth/confirm-email-bar/confirm-email-bar';
import { Consent } from './core/consent/consent';
import { ExplorerStatus } from './core/header/explorer-status';
import { Header } from './core/header/header';
import { UnreadNotifications } from './core/notifications/unread-notifications';
import { Analytics } from './shared/analytics/analytics';

// Elements that light up under the pointer, and the cards among them that also tilt.
const GLASS = '.button, .card, .table tbody tr';
const TILTING = 'a.card, article.card';

@Component({
  imports: [ConfirmEmailBar, Header, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
  host: {
    '(document:pointermove)': 'followPointer($event)',
    '(document:pointerdown)': 'pressCard()',
    '(document:pointerup)': 'releaseCard()',
    '(document:pointerout)': 'leaveWindow($event)',
  },
})
export class App {
  protected readonly consent = inject(Consent);
  private readonly status = inject(ExplorerStatus);
  protected readonly account = inject(Account);
  private readonly unreadNotifications = inject(UnreadNotifications);
  // Injected only to start page-view tracking for the whole visit.
  private readonly analytics = inject(Analytics);

  // The glass element under the pointer, and whether the mouse button is held on it.
  private lit: HTMLElement | null = null;
  private pressed = false;
  private readonly still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // A user who is still logged in from an earlier visit sees their unread count on the bell,
  // and new notifications reach it while the app is open.
  constructor() {
    void this.unreadNotifications.reload();
    void this.unreadNotifications.connect();
  }

  protected refresh() {
    this.status.reload();
    this.account.recheck();
  }

  // The light follows the pointer: the element under it gets the pointer position
  // (--mx, --my) and --glow 1, which the global styles use for its light spot.
  protected followPointer(event: PointerEvent) {
    const element = (event.target as Element).closest<HTMLElement>(GLASS);
    if (element !== this.lit) {
      this.darken();
      this.lit = element;
    }
    if (!element) {
      return;
    }

    const box = element.getBoundingClientRect();
    const x = Math.min(1, Math.max(0, (event.clientX - box.left) / box.width));
    const y = Math.min(1, Math.max(0, (event.clientY - box.top) / box.height));
    element.style.setProperty('--mx', `${x * 100}%`);
    element.style.setProperty('--my', `${y * 100}%`);
    element.style.setProperty('--glow', '1');

    // A tilting card leans toward the pointer and lifts a little.
    if (element.matches(TILTING) && !this.still) {
      element.style.setProperty('--rx', `${(0.5 - y) * 9}deg`);
      element.style.setProperty('--ry', `${(x - 0.5) * 11}deg`);
      element.style.setProperty('--lift', '-6px');
      element.style.setProperty('--scale', this.pressed ? '0.99' : '1.015');
    }
  }

  // Holding the mouse button on a tilting card presses it down slightly.
  protected pressCard() {
    this.pressed = true;
    if (this.lit?.matches(TILTING) && !this.still) {
      this.lit.style.setProperty('--scale', '0.99');
    }
  }

  protected releaseCard() {
    this.pressed = false;
    if (this.lit?.matches(TILTING) && !this.still) {
      this.lit.style.setProperty('--scale', '1.015');
    }
  }

  // The pointer left the browser window, so nothing stays lit.
  protected leaveWindow(event: PointerEvent) {
    if (!event.relatedTarget) {
      this.darken();
      this.lit = null;
    }
  }

  // Removing the properties returns the element to its still look, with a transition.
  // The pointer position stays, so the light fades out where it was.
  private darken() {
    for (const property of ['--glow', '--rx', '--ry', '--lift', '--scale']) {
      this.lit?.style.removeProperty(property);
    }
  }
}
