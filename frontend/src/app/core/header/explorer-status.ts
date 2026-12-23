import { httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { Auth } from '../auth/auth';
import { CartData, ExperienceData, WalletData } from '../module-data';

// The XP, the wallet balance and the number of tours in the cart, shown in the header on every
// page. They outlive every page, so they live here. Each one loads by itself after login and
// disappears after logout, because its address depends on the current user; App calls reload()
// on every page change, so a purchase or a solved quiz shows on the next page at the latest.
// A value that could not be loaded is null, and the header leaves it out.
@Injectable({ providedIn: 'root' })
export class ExplorerStatus {
  private readonly auth = inject(Auth);

  // Administrators have a wallet, but no XP and no cart.
  readonly isExplorer = computed(() => this.auth.user()?.roles.includes('explorer') ?? false);

  private readonly experienceResource = httpResource<ExperienceData>(() =>
    this.isExplorer() ? '/api/games/experience/progress' : undefined,
  );
  private readonly walletResource = httpResource<WalletData>(() =>
    this.auth.isLoggedIn() ? '/api/payment/wallet/me?page=1&pageSize=1' : undefined,
  );
  private readonly cartResource = httpResource<CartData>(() =>
    this.isExplorer() ? '/api/payment/cart' : undefined,
  );

  readonly experience = computed(() =>
    this.experienceResource.hasValue() ? this.experienceResource.value() : null,
  );
  readonly balance = computed(() =>
    this.walletResource.hasValue() ? this.walletResource.value().balance : null,
  );
  readonly cartCount = computed(() =>
    this.cartResource.hasValue() ? this.cartResource.value().items.length : null,
  );

  // How far the explorer is from the current title to the next one, from 0 to 100.
  // With the highest title there is nothing left to fill, so the bar is full.
  readonly titleProgress = computed(() => {
    const experience = this.experience();
    if (experience === null) {
      return 0;
    }
    if (experience.nextTitle === null) {
      return 100;
    }
    const start = experience.currentTitle.requiredExperience;
    const end = experience.nextTitle.requiredExperience;
    return ((experience.totalExperience - start) / (end - start)) * 100;
  });

  reload(): void {
    this.experienceResource.reload();
    this.walletResource.reload();
    this.cartResource.reload();
  }
}
