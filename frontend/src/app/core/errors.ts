import { HttpErrorResponse } from '@angular/common/http';

/** The message to show for a failed request. The API sends readable ProblemDetails. */
export function messageFrom(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    // The dev proxy and hosting platforms answer 502-504 when the API itself is down.
    if (error.status === 0 || (error.status >= 502 && error.status <= 504)) {
      return "Can't reach the server. Check your connection and try again.";
    }
    const fieldErrors = Object.values(error.error?.errors ?? {}).flat();
    const message = error.error?.detail ?? fieldErrors[0];
    if (typeof message === 'string') return message;
    if (error.status === 401) return "You've been signed out. Sign in again in a new tab, then come back here.";
  }
  return 'Something went wrong. Please try again.';
}
