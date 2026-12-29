import { Routes } from '@angular/router';
import { Home } from './home/home';
import { AccountDetail } from './account-banning/account-detail/account-detail';
import { AccountList } from './account-banning/account-list/account-list';
import { ChangePassword } from './auth/change-password/change-password';
import { ConfirmEmail } from './auth/confirm-email/confirm-email';
import { ForgotPassword } from './auth/forgot-password/forgot-password';
import { Login } from './auth/login/login';
import { Register } from './auth/register/register';
import { ResetPassword } from './auth/reset-password/reset-password';
import { Chat } from './chat/chat';
import { Images } from './images/images';
import { MapPage } from './map/map';
import { AnalyticsDashboard } from './analytics-dashboard/analytics-dashboard';
import { Caches } from './caches/caches';
import { Neighbourhoods } from './neighbourhoods/neighbourhoods';
import { NotFound } from './not-found/not-found';
import { Notifications } from './notifications/notifications';
import { NotificationPreferences } from './notifications/notification-settings/notification-preferences/notification-preferences';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  // The server writes the next two addresses into its messages (AccountEmails in Identity).
  { path: 'confirm-email', component: ConfirmEmail },
  { path: 'reset-password', component: ResetPassword },
  { path: 'forgot-password', component: ForgotPassword },
  { path: 'change-password', component: ChangePassword },
  { path: 'images', component: Images },
  { path: 'map', component: MapPage },
  { path: 'admin/caches', component: Caches },
  { path: 'admin/analytics', component: AnalyticsDashboard },
  { path: 'admin/map', component: Neighbourhoods },
  { path: 'admin/users', component: AccountList },
  { path: 'admin/users/:id', component: AccountDetail },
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
