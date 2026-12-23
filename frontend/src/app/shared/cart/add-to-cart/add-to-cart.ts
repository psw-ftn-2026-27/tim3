import { Component, computed, inject, input, signal } from '@angular/core';
import { serverMessage } from '../../util/server-message';
import { Cart } from '../cart';

// Adds a tour to the cart and leaves the user on the page they are on.
@Component({
  selector: 'app-add-to-cart',
  styleUrl: './add-to-cart.scss',
  templateUrl: './add-to-cart.html',
})
export class AddToCart {
  private readonly cart = inject(Cart);

  readonly tourId = input.required<string>();
  readonly tourName = input.required<string>();
  // The main button of the page, instead of an ordinary one.
  readonly primary = input(false);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // Bridges the moment between the answer and the reloaded cart.
  private readonly added = signal(false);
  protected readonly inCart = computed(() => this.added() || this.cart.has(this.tourId()));

  protected async add(): Promise<void> {
    if (this.pending() || this.inCart()) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.cart.add(this.tourId());
      this.added.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not add the tour to your cart.'));
    } finally {
      this.pending.set(false);
    }
  }
}
