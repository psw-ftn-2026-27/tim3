import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

// Shown for every address that no route matches.
@Component({
  imports: [RouterLink],
  selector: 'app-not-found',
  templateUrl: './not-found.html',
})
export class NotFound {}
