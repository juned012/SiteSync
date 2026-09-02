// src/app/core/interceptors/api.interceptor.ts
import { HttpInterceptorFn, HttpRequest, HttpHandlerFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

export const apiInterceptor: HttpInterceptorFn = (req: HttpRequest<unknown>, next: HttpHandlerFn) => {
  // Never set Content-Type: application/json when uploading FormData (browser must set multipart/form-data boundary)
  if (req.body instanceof FormData) {
    return next(req);
  }

  const headers: Record<string, string> = {};
  if (!req.headers.has('Content-Type')) {
    headers['Content-Type'] = 'application/json';
  }

  const cloned = Object.keys(headers).length > 0 ? req.clone({ setHeaders: headers }) : req;

  return next(cloned).pipe(
    catchError((err) => {
      return throwError(() => err);
    })
  );
};

