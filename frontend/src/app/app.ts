import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { homeFor } from './shared/models';
import { Icon } from './shared/icon';

@Component({ imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon], selector: 'app-root', templateUrl: './app.html' })
export class App {
  readonly auth = inject(AuthService); private router = inject(Router);
  home(): string { return homeFor(this.auth.user()!.role); }
  roleName(): string { return this.auth.user()?.role === 'ClaimsOfficer' ? 'Claims officer' : this.auth.user()?.role || ''; }
  initials(): string { return this.auth.user()?.name.split(' ').map(n => n[0]).slice(0, 2).join('') || ''; }
  logout(): void { this.auth.clear(); void this.router.navigate(['/login']); }
}
