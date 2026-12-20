import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { authInterceptor } from '@core/auth/auth.interceptor';
import { errorInterceptor } from '@core/http/error.interceptor';
import { routes } from './app.routes';

/**
 * Application-wide providers. There is no NgModule and no zone.js:
 * Angular 22 apps are standalone and zoneless by default, and signals drive change detection.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Order matters: authInterceptor adds the token first; on the way back
    // errorInterceptor sees the error before authInterceptor handles 401.
    provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
  ],
};
