import { Component, inject } from '@angular/core';
import { Auth } from '../auth/auth';
import { Dashboard } from './dashboard/dashboard';
import { Landing } from './landing/landing';

// Visitors see what Explorer is; a logged-in user sees their own dashboard.
@Component({
  imports: [Dashboard, Landing],
  selector: 'app-home',
  templateUrl: './home.html',
})
export class Home {
  protected readonly auth = inject(Auth);
}
