import { Component, computed, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

// The round button with the user's initial, and the menu it opens: the user's own pages, the
// theme switch and logout. Escape, a choice or a click beside the menu closes it.
@Component({
  imports: [RouterLink],
  selector: 'app-user-menu',
  styleUrl: './user-menu.scss',
  templateUrl: './user-menu.html',
  host: { '(document:keydown.escape)': 'close()' },
})
export class UserMenu {
  readonly email = input.required<string>();
  readonly isExplorer = input.required<boolean>();
  readonly dark = input.required<boolean>();
  // Carries the clicked element, because the new theme spreads from it.
  readonly toggleTheme = output<HTMLElement>();
  readonly logout = output();

  protected readonly initial = computed(() => this.email().charAt(0).toUpperCase());
  protected readonly open = signal(false);

  // Only explorers have these pages.
  protected readonly links = [
    { path: '/social/profile', label: 'My profile' },
    { path: '/games/progress', label: 'My progress' },
    { path: '/exploration/purchased', label: 'Purchased tours' },
    { path: '/exploration/mine', label: 'My tours' },
    { path: '/payment/gift-cards', label: 'Gift cards' },
    { path: '/payment/coupons', label: 'My coupons' },
  ];

  protected close(): void {
    this.open.set(false);
  }

  protected switchTheme(event: Event): void {
    this.toggleTheme.emit(event.currentTarget as HTMLElement);
  }

  protected leave(): void {
    this.close();
    this.logout.emit();
  }
}
