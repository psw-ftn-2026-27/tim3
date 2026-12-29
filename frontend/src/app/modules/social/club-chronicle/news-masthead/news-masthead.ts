import { Component, input } from '@angular/core';

// The name of the club across the top of its news, between two thin lines.
@Component({
  selector: 'app-news-masthead',
  styleUrl: './news-masthead.scss',
  templateUrl: './news-masthead.html',
})
export class NewsMasthead {
  readonly name = input.required<string>();
}
