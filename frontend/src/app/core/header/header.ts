import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Auth } from '../auth/auth';
import { UnreadNotifications } from '../notifications/unread-notifications';
import { Theme } from '../theme/theme';
import { ExplorerStatus } from './explorer-status';
import { StatusChips } from './status-chips/status-chips';
import { SubscriptionLink } from './subscription-link/subscription-link';
import { UserMenu } from './user-menu/user-menu';

// Nobody wants to return to these after logging in, so they pass on the address they were given.
const ACCOUNT_PAGES = ['login', 'register', 'forgot-password', 'reset-password', 'confirm-email'];

// The bar at the top of every page: the main links, the explorer's XP, wallet and cart, the
// bell and the account menu. Under it are the pages of the open module. On a phone or a tablet
// the main links move to a bar at the bottom of the screen (see header.scss).
@Component({
  imports: [RouterLink, RouterLinkActive, StatusChips, SubscriptionLink, UserMenu],
  selector: 'app-header',
  styleUrl: './header.scss',
  templateUrl: './header.html',
})
export class Header {
  private readonly router = inject(Router);
  protected readonly auth = inject(Auth);
  protected readonly theme = inject(Theme);
  protected readonly status = inject(ExplorerStatus);
  protected readonly unreadNotifications = inject(UnreadNotifications);

  // The icon is the path of a 24 x 24 line drawing; only the bar at the bottom shows it.
  protected readonly links = [
    { path: '/', label: 'Home', exact: true, icon: 'M3 11l9-8 9 8v10h-6v-6H9v6H3z' },
    {
      path: '/exploration',
      label: 'Tours',
      exact: false,
      icon: 'M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3zM9 3v15M15 6v15',
    },
    {
      path: '/games',
      label: 'Games',
      exact: false,
      icon: 'M6 11h4M8 9v4M15 12h.01M18 10h.01M17.3 5H6.7a4 4 0 0 0-4 3.6L2 16a3 3 0 0 0 5.1 2.1L9 16h6l1.9 2.1A3 3 0 0 0 22 16l-.7-7.4a4 4 0 0 0-4-3.6z',
    },
    {
      path: '/social',
      label: 'Social',
      exact: false,
      icon: 'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 3a4 4 0 1 1 0 8 4 4 0 0 1 0-8zM22 21v-2a4 4 0 0 0-3-3.9M16 3.1a4 4 0 0 1 0 7.8',
    },
  ];

  // The pages of each module that this user may open, shown while the module is open.
  // Bundles, coupons, partner pages and trial analytics belong to Payment, but the user reaches
  // them from Tours, where tours are bought and sold. The wallet's own pages have tabs in Payment.
  protected readonly modules = computed(() => {
    const loggedIn = this.auth.isLoggedIn();
    const explorer = this.status.isExplorer();
    const administrator = this.auth.user()?.roles.includes('administrator') ?? false;
    return [
      {
        name: 'exploration',
        label: 'Tours',
        links: [
          { path: '/exploration', label: 'Browse', exact: true, shown: true },
          { path: '/payment/bundles', label: 'Bundles', exact: true, shown: explorer },
          { path: '/exploration/purchased', label: 'My trips', exact: false, shown: explorer },
          { path: '/exploration/mine', label: 'My tours', exact: false, shown: explorer },
          {
            path: '/payment/bundles/manage',
            label: 'My bundles',
            exact: false,
            shown: explorer,
          },
          { path: '/payment/coupons', label: 'My coupons', exact: false, shown: explorer },
          {
            path: '/payment/partner-campaigns',
            label: 'Partner Campaigns',
            exact: false,
            shown: explorer,
          },
          {
            path: '/payment/partner-collections',
            label: 'My Partner Collections',
            exact: false,
            shown: explorer,
          },
          { path: '/payment/subscription', label: 'Subscription', exact: false, shown: explorer },
          {
            path: '/payment/subscription-prices',
            label: 'Subscription prices',
            exact: false,
            shown: administrator,
          },
          { path: '/payment/earnings', label: 'Earnings', exact: false, shown: explorer },
          {
            path: '/payment/platform-earnings',
            label: 'Platform earnings',
            exact: false,
            shown: administrator,
          },
        ],
      },
      {
        name: 'games',
        label: 'Games',
        links: [
          { path: '/games', label: 'Play', exact: true, shown: !administrator },
          { path: '/games/progress', label: 'My progress', exact: false, shown: explorer },
          { path: '/games/quizzes', label: 'Quizzes', exact: false, shown: administrator },
          {
            path: '/games/challenges',
            label: 'Social challenges',
            exact: false,
            shown: administrator,
          },
          {
            path: '/games/location-challenges',
            label: 'Location challenges',
            exact: false,
            shown: administrator,
          },
          {
            path: '/games/thematic-challenges',
            label: 'Thematic challenges',
            exact: false,
            shown: administrator,
          },
        ],
      },
      {
        name: 'social',
        label: 'Social',
        links: [
          { path: '/social', label: 'Blogs', exact: true, shown: true },
          { path: '/social/mine', label: 'My blogs', exact: false, shown: loggedIn },
          { path: '/social/clubs', label: 'Clubs', exact: false, shown: loggedIn },
          { path: '/social/profile', label: 'My profile', exact: false, shown: explorer },
        ],
      },
    ].map((module) => ({ ...module, links: module.links.filter((link) => link.shown) }));
  });

  // The open page with its parameters, so a guest who logs in from the header returns to it.
  protected readonly returnUrl = computed<string | null>(() => {
    const url = this.router.lastSuccessfulNavigation()?.finalUrl;
    if (!url) {
      return null;
    }
    const firstSegment = url.root.children['primary']?.segments[0]?.path;
    if (firstSegment === undefined) {
      return null;
    }
    return ACCOUNT_PAGES.includes(firstSegment)
      ? (url.queryParams['returnUrl'] ?? null)
      : url.toString();
  });

  // Position and width of the shared pill behind the main links, in pixels.
  protected readonly indicatorLeft = signal(0);
  protected readonly indicatorWidth = signal(0);
  protected readonly indicatorShown = signal(false);
  // True when the pill moves from one link to another instead of appearing.
  protected readonly indicatorSliding = signal(false);

  protected moveIndicator(event: Event): void {
    const link = event.currentTarget as HTMLElement;
    // A visible pill glides to the new link; a hidden one appears under it and grows from its centre.
    this.indicatorSliding.set(this.indicatorShown());
    this.indicatorLeft.set(link.offsetLeft);
    this.indicatorWidth.set(link.offsetWidth);
    this.indicatorShown.set(true);
  }

  protected hideIndicator(): void {
    this.indicatorSliding.set(false);
    this.indicatorShown.set(false);
  }

  protected hideIndicatorOnBlur(event: FocusEvent): void {
    // Moving focus from one link to the next keeps the pill, so it can glide.
    const links = event.currentTarget as HTMLElement;
    if (!links.contains(event.relatedTarget as Node | null)) {
      this.hideIndicator();
    }
  }

  protected toggleTheme(event: Event): void {
    this.theme.toggle(event.currentTarget as HTMLElement);
  }

  // Leaves the page before logging out, so no private data stays on the screen. A page with unsaved
  // changes may keep the user, and then they stay logged in. On the home page there is nowhere to
  // go: the router would answer false there too, so it is not asked.
  protected async logout(): Promise<void> {
    if (this.router.url !== '/' && (await this.router.navigate(['/'])) === false) {
      return;
    }
    await this.auth.logout();
  }
}
