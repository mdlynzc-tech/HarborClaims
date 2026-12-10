import { inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService); const router = inject(Router);
  const localApi = request.url.startsWith('/api/');
  if (localApi && auth.token) request = request.clone({ setHeaders: { Authorization: `Bearer ${auth.token}` } });
  return next(request).pipe(catchError(error => {
    if (localApi && error.status === 401 && !request.url.endsWith('/auth/login')) {
      auth.clear(); void router.navigate(['/login']);
    }
    return throwError(() => error);
  }));
};
