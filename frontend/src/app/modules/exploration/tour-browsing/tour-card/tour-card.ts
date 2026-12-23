import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AddToCart } from '../../../../shared/cart/add-to-cart/add-to-cart';
import { TourDto } from '../../api/exploration-api-types';

@Component({
  imports: [AddToCart, RouterLink],
  selector: 'app-tour-card',
  styleUrl: './tour-card.scss',
  templateUrl: './tour-card.html',
})
export class TourCard {
  readonly tour = input.required<TourDto>();
  // null: the tour has no price yet; undefined: the page does not show prices.
  readonly priceInEc = input<number | null>();
  // The page that a click on the card opens.
  readonly detailsLink = input.required<string>();
  // The button beside the price: add the tour to the cart, open a bought one, or a note that it is
  // the author's own.
  readonly action = input<'none' | 'buy' | 'open' | 'own'>('none');

  // How many of the three difficulty bars are filled.
  protected readonly level = computed(() => {
    const levels = { Easy: 1, Moderate: 2, Hard: 3 };
    return levels[this.tour().difficulty];
  });
}
