import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ProblemDetails } from '../models/problem-details.model';
import { ToastService } from '../services/toast.service';

// Backend returns RFC 7807 ProblemDetails for every error status; this turns
// that into a single toast so components don't each need their own HTTP error handling.
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const problem = error.error as ProblemDetails | undefined;
      const message = describeError(error, problem);

      toast.error(message);
      return throwError(() => error);
    })
  );
};

function describeError(error: HttpErrorResponse, problem: ProblemDetails | undefined): string {
  if (problem?.errors) {
    return Object.values(problem.errors).flat().join(' ');
  }

  if (problem?.detail) {
    return problem.detail;
  }

  if (error.status === 0) {
    return "Can't reach the booking service. Is the API running?";
  }

  return 'Something went wrong. Please try again.';
}
