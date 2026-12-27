import { Routes } from '@angular/router';
import { Home } from './home/home';
import { Login } from './auth/login/login';
import { Register } from './auth/register/register';
import { Chat } from './chat/chat';
import { Images } from './images/images';
import { MapPage } from './map/map';
import { AnalyticsDashboard } from './analytics-dashboard/analytics-dashboard';
import { Caches } from './caches/caches';
import { NotFound } from './not-found/not-found';
import { Notifications } from './notifications/notifications';
import { NotificationPreferences } from './notifications/notification-settings/notification-preferences/notification-preferences';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: 'images', component: Images },
  { path: 'map', component: MapPage },
  { path: 'admin/caches', component: Caches },
  { path: 'admin/analytics', component: AnalyticsDashboard },
  { path: 'chat/tours/:tourId', component: Chat },
  { path: 'chat/challenges/:challengeId', component: Chat },
  { path: 'chat/users/:firstUserId/:secondUserId', component: Chat },
  { path: 'notifications', component: Notifications },
  { path: 'notifications/settings', component: NotificationPreferences },
  {
    path: 'exploration',
    loadChildren: () =>
      import('../modules/exploration/exploration.routes').then((m) => m.explorationRoutes),
  },
  {
    path: 'games',
    loadChildren: () => import('../modules/games/games.routes').then((m) => m.gamesRoutes),
  },
  {
    path: 'social',
    loadChildren: () => import('../modules/social/social.routes').then((m) => m.socialRoutes),
  },
  {
    path: 'payment',
    loadChildren: () => import('../modules/payment/payment.routes').then((m) => m.paymentRoutes),
  },
  // The last one, because it matches every address.
  { path: '**', component: NotFound },
];
