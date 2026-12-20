import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Guards only improve navigation. The server checks every request again.

export const signedInGuard: CanActivateFn = () =>
  inject(AuthService).user() !== null || inject(Router).createUrlTree(['/login']);

export const reviewerGuard: CanActivateFn = () =>
  inject(AuthService).canReview() || inject(Router).createUrlTree(['/documents']);

export const adminGuard: CanActivateFn = () =>
  inject(AuthService).isAdmin() || inject(Router).createUrlTree(['/documents']);
