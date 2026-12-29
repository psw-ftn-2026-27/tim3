import { Component, input, output } from '@angular/core';

// The edition line of the club news: the month on show and the arrows to the older and the newer one.
@Component({
  selector: 'app-news-edition',
  styleUrl: './news-edition.scss',
  templateUrl: './news-edition.html',
})
export class NewsEdition {
  // "December 2026 · 3 stories"
  readonly label = input.required<string>();
  readonly hasOlder = input.required<boolean>();
  readonly hasNewer = input.required<boolean>();

  readonly older = output<void>();
  readonly newer = output<void>();
}
