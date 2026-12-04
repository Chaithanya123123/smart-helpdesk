import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { UserRole } from './models';

/** Signed-in users only; others go to /login and come back afterwards. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  return auth.isLoggedIn()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** Keeps signed-in users away from the login and register pages. */
export const guestGuard: CanActivateFn = () =>
  inject(AuthService).isLoggedIn() ? inject(Router).createUrlTree(['/tickets']) : true;

/** Usage: canActivate: [roleGuard('Agent', 'Admin')] */
export const roleGuard =
  (...roles: UserRole[]): CanActivateFn =>
  () =>
    inject(AuthService).hasRole(...roles) ? true : inject(Router).createUrlTree(['/tickets']);
