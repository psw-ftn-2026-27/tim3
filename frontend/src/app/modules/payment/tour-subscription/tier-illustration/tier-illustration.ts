import { Component, input } from '@angular/core';

// The drawing at the top of a tier card: a map for Free, a compass for Rare, a mountain under
// stars for Epic. The card's hover animation moves the parts marked with a class.
@Component({
  selector: 'app-tier-illustration',
  templateUrl: './tier-illustration.html',
  styleUrl: './tier-illustration.scss',
})
export class TierIllustration {
  readonly tier = input.required<'Free' | 'Rare' | 'Epic'>();
}
