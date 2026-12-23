import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { JourneyMap } from '../journey-map/journey-map';

@Component({
  imports: [JourneyMap, RouterLink],
  selector: 'app-landing',
  styleUrl: './landing.scss',
  templateUrl: './landing.html',
})
export class Landing {}
