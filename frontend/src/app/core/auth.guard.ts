import { inject } from '@angular/core';
import { type CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const requireSignIn: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = await auth.restore().catch(() => null);
  return user ? true : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};
