import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding, withViewTransitions } from '@angular/router';
import { routes } from './core/app.routes';
import { authInterceptor } from './core/auth/auth-interceptor';
import { statusInterceptor } from './core/header/status-interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Every navigation is a view transition. The page itself swaps at once (styles/_base.scss);
    // only an element with a view-transition-name, such as the open Payment tab, moves.
    provideRouter(
      routes,
      withComponentInputBinding(),
      withViewTransitions({ skipInitialTransition: true }),
    ),
    provideHttpClient(withInterceptors([authInterceptor, statusInterceptor])),
  ],
};
