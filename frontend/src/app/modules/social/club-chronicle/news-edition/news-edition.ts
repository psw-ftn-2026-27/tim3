import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';

// The months of one year that have stories, as the month picker lists them under that year.
export interface EditionYear {
  year: number;
  months: { value: string; label: string }[];
}

// The edition line of the club news: the picker of the month on show, between the arrows to the
// older and the newer one. The page owns the form, so the arrows and the picker change one value.
@Component({
  imports: [FormField],
  selector: 'app-news-edition',
  styleUrl: './news-edition.scss',
  templateUrl: './news-edition.html',
})
export class NewsEdition {
  readonly month = input.required<FieldTree<string>>();
  readonly years = input.required<EditionYear[]>();
  readonly hasOlder = input.required<boolean>();
  readonly hasNewer = input.required<boolean>();

  readonly older = output<void>();
  readonly newer = output<void>();
}
