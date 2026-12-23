import { Component } from '@angular/core';

// A drawn map with a tour route on it, only for decoration. The page that shows it names a
// scroll timeline --story, and the route is drawn along with it.
@Component({
  host: { 'aria-hidden': 'true' },
  selector: 'app-journey-map',
  styleUrl: './journey-map.scss',
  templateUrl: './journey-map.html',
})
export class JourneyMap {}
