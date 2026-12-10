import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { friendlyError, homeFor } from '../../shared/models';

@Component({
  imports: [ReactiveFormsModule],
  template: `
  <main class="login-page">
    <section class="login-story"><a class="brand" href="/"><span class="brand-symbol">h</span><span>harbor<span class="brand-dot">.</span><small>CLAIMS MANAGEMENT</small></span></a>
      <div class="story-main"><span class="eyebrow">CLARITY AT EVERY STEP</span><h1>A clearer path<br>from claim<br>to resolution<span>.</span></h1><p>One connected workspace. Thoughtful decisions.<br>A transparent claims experience for everyone.</p>
      <div class="story-steps"><div><i>01</i><span>Submit with confidence</span></div><div><i>02</i><span>Review with clarity</span></div><div><i>03</i><span>Resolve with a record</span></div></div></div>
      <footer>Fictional assessment application <span>LOCAL ONLY</span></footer>
    </section>
    <section class="login-form-area"><div class="login-card"><div class="local-tag"><i></i> Your local workspace</div><h2>Welcome to Harbor</h2><p class="muted">Sign in to your claims workspace.</p>
      @if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
      <form [formGroup]="form" (ngSubmit)="login()" class="stack">
        <label>Email address<input type="email" formControlName="email" autocomplete="username" placeholder="you@example.com" /></label>
        @if (form.controls.email.touched && form.controls.email.invalid) {<small class="field-error">Enter a valid email address.</small>}
        <label>Password<input type="password" formControlName="password" autocomplete="current-password" placeholder="Enter your password" /></label>
        <button class="btn btn-primary btn-wide" type="submit" [disabled]="busy()">{{ busy() ? 'Signing in…' : 'Sign in to workspace' }} <span aria-hidden="true">→</span></button>
      </form>
      <div class="demo-login"><div class="divider-label">EXPLORE THE LOCAL DEMO</div><p>Sign in with a seeded account. Each uses real backend authentication.</p><div class="demo-buttons">
        <button class="btn btn-quiet" [disabled]="busy()" (click)="demo('claimant')">Claimant</button><button class="btn btn-quiet" [disabled]="busy()" (click)="demo('officer')">Officer</button><button class="btn btn-quiet" [disabled]="busy()" (click)="demo('manager')">Manager</button>
      </div><small>Demo password: <code>Demo!Claims2026</code></small></div>
      <p class="login-disclaimer">All accounts and claims are fictional. No real payments or messages are sent. Sessions are kept in memory; refreshing signs you out.</p>
    </div></section>
  </main>`
})
export class Login {
  private auth = inject(AuthService); private router = inject(Router); private fb = inject(FormBuilder);
  readonly busy = signal(false); readonly error = signal('');
  readonly form = this.fb.nonNullable.group({ email: ['', [Validators.required, Validators.email]], password: ['', Validators.required] });
  async login(): Promise<void> {
    this.form.markAllAsTouched(); if (this.form.invalid || this.busy()) return;
    this.busy.set(true); this.error.set('');
    try { const { email, password } = this.form.getRawValue(); const user = await this.auth.login(email, password); await this.router.navigateByUrl(homeFor(user.role)); }
    catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); }
  }
  demo(role: string): void { this.form.setValue({ email: `${role}@harbor.example`, password: 'Demo!Claims2026' }); void this.login(); }
}
