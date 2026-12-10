import { Routes } from '@angular/router';
import { authGuard, landingGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login').then(m => m.Login) },
  { path: 'claimant', canActivate: [authGuard], data: { roles: ['Claimant'] }, loadComponent: () => import('./features/claimant/dashboard').then(m => m.ClaimantDashboard) },
  { path: 'claimant/new', canActivate: [authGuard], data: { roles: ['Claimant'] }, loadComponent: () => import('./features/claimant/submit-claim').then(m => m.SubmitClaim) },
  { path: 'officer', canActivate: [authGuard], data: { roles: ['ClaimsOfficer'] }, loadComponent: () => import('./features/officer/workspace').then(m => m.OfficerWorkspace) },
  { path: 'manager', canActivate: [authGuard], data: { roles: ['Manager'] }, loadComponent: () => import('./features/manager/dashboard').then(m => m.ManagerDashboard) },
  { path: 'manager/claims', canActivate: [authGuard], data: { roles: ['Manager'] }, loadComponent: () => import('./features/manager/claims').then(m => m.ManagerClaims) },
  { path: 'manager/audit', canActivate: [authGuard], data: { roles: ['Manager'] }, loadComponent: () => import('./features/manager/audit').then(m => m.ManagerAudit) },
  { path: 'claims/:id', canActivate: [authGuard], loadComponent: () => import('./features/claims/detail').then(m => m.ClaimDetails) },
  { path: '', pathMatch: 'full', canActivate: [landingGuard], children: [] },
  { path: '**', redirectTo: '' }
];
