import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

// Next to the balance and the cart: "Go Pro" for an explorer on Free, the tier for a subscriber.
// Both lead to the subscription page.
@Component({
  imports: [RouterLink],
  selector: 'app-subscription-link',
  styleUrl: './subscription-link.scss',
  templateUrl: './subscription-link.html',
})
export class SubscriptionLink {
  readonly tier = input.required<'Rare' | 'Epic' | null>();
}
