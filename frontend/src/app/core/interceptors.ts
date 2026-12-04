import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ProblemDetails } from './models';

/** Adds the JWT to every API call. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token();
  if (!token || !req.url.startsWith('/api')) {
    return next(req);
  }
  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

/**
 * Central error handling: 401 signs the user out, other errors show a snackbar
 * with the API's ProblemDetails message. 400s are left to the form that sent them.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const snackBar = inject(MatSnackBar);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const isLogin = req.url.endsWith('/auth/login');
        if (error.status === 401 && !isLogin) {
          auth.logout();
          snackBar.open('Your session has expired. Please sign in again.', 'OK', {
            duration: 5000,
          });
        } else if (error.status !== 400 && !isLogin) {
          snackBar.open(problemMessage(error), 'Dismiss', { duration: 6000 });
        }
      }
      return throwError(() => error);
    }),
  );
};

export function problemMessage(error: HttpErrorResponse): string {
  if (error.status === 0) return 'Cannot reach the server. Check your connection.';
  const problem = error.error as ProblemDetails | null;
  return problem?.detail ?? problem?.title ?? `Request failed (${error.status}).`;
}
