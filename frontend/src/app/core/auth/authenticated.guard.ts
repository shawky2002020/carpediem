import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { SessionService } from './session.service';

export const authenticatedGuard: CanActivateFn = (_route, state) => {
  const session = inject(SessionService);
  const router = inject(Router);
  return session.ensureLoaded().pipe(
    map(() => !session.isAuthenticated() ? router.createUrlTree(['/sign-in']) : session.requiresPhotoSetup() && state.url.split('?')[0] !== '/profile/setup' ? router.createUrlTree(['/profile/setup']) : true),
  );
};
