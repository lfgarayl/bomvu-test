import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { RecruiterService } from './recruiter.service';

/** Sends the chosen recruiter with every change. */
export const recruiterInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.method === 'GET') {
    return next(request);
  }
  const id = inject(RecruiterService).selectedId();
  return next(id ? request.clone({ setHeaders: { 'X-Recruiter-Id': id } }) : request);
};
