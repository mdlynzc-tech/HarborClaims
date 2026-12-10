import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { ClaimDetail, friendlyError } from '../../shared/models';

@Component({ imports: [ReactiveFormsModule, RouterLink], template: `
  <a class="back-link" routerLink="/claimant">← Back to my claims</a><div class="page-heading"><div><span class="eyebrow">LET'S GET STARTED</span><h1>Submit a claim</h1><p>Tell us what happened. Your claims officer will take it from here.</p></div><span class="pill-outline">Motor & property</span></div>
  <div class="form-layout"><form class="panel claim-form" [formGroup]="form" (ngSubmit)="submit()">
    @if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
    <section class="form-section"><div class="section-title"><span>01</span><div><h2>Policy details</h2><p>Choose the cover relevant to this incident.</p></div></div><div class="form-grid">
      <label>Claim type<select formControlName="claimType"><option value="Motor">Motor</option><option value="Property">Property</option></select></label><label>Market<select formControlName="marketCode"><option value="SG">Singapore</option><option value="AU">Australia</option></select></label>
      <label class="span-two">Policy reference<input formControlName="policyReference" placeholder="e.g. FICTIONAL-POL-001" maxlength="50" /><small>Letters, numbers, hyphens and slashes only.</small></label>
    </div></section>
    <section class="form-section"><div class="section-title"><span>02</span><div><h2>Incident information</h2><p>A clear account helps us review your claim.</p></div></div><div class="form-grid">
      <label>Incident date<input type="date" formControlName="incidentDate" [max]="today" min="1900-01-01" /></label><label>Incident location<input formControlName="incidentLocation" placeholder="Street, city or property location" maxlength="200" /></label>
      <label class="span-two">What happened?<textarea formControlName="incidentDescription" rows="5" placeholder="Describe the incident and include any supporting information…" maxlength="4000"></textarea><small>At least 10 characters. Do not enter real personal information.</small></label>
    </div></section>
    <section class="form-section"><div class="section-title"><span>03</span><div><h2>Estimated claim amount</h2><p>An estimate is enough to begin the review.</p></div></div><div class="form-grid"><label>Currency<select formControlName="currencyCode"><option value="SGD">SGD — Singapore dollar</option><option value="AUD">AUD — Australian dollar</option><option value="USD">USD — US dollar</option></select></label><label>Estimated amount<input type="number" formControlName="estimatedClaimAmount" min="0.01" max="100000000" step="0.01" placeholder="0.00" /><small>Positive amount, up to two decimal places.</small></label></div></section>
    @if (attempted() && form.invalid) {<p class="field-error" role="alert">Please complete all required fields with valid information.</p>}
    <div class="form-actions"><a class="btn btn-quiet" routerLink="/claimant">Cancel</a><button class="btn btn-primary" type="submit" [disabled]="busy()">{{ busy() ? 'Submitting…' : 'Submit claim' }} <span aria-hidden="true">→</span></button></div>
  </form><aside class="form-aside"><div class="panel"><span class="aside-icon">✓</span><h3>What happens next?</h3><ol><li>Your claim enters the review queue.</li><li>An officer picks up your claim.</li><li>You'll see requests and decisions here.</li></ol><div class="aside-note">Every status change is recorded. You can track progress from your dashboard.</div></div><p class="footnote">Local demonstration only. Policy coverage is not verified. Document uploads are not included.</p></aside></div>
` })
export class SubmitClaim {
  private fb = inject(FormBuilder); private api = inject(ApiService); private router = inject(Router);
  readonly today = new Date().toISOString().slice(0, 10); readonly busy = signal(false); readonly error = signal(''); readonly attempted = signal(false);
  readonly form = this.fb.nonNullable.group({ claimType: ['Motor', Validators.required], marketCode: ['SG', Validators.required],
    policyReference: ['', [Validators.required, Validators.minLength(3), Validators.pattern(/^[A-Za-z0-9][A-Za-z0-9/-]*$/)]],
    incidentDate: ['', Validators.required], incidentLocation: ['', [Validators.required, Validators.minLength(3)]],
    incidentDescription: ['', [Validators.required, Validators.minLength(10)]], currencyCode: ['SGD', Validators.required], estimatedClaimAmount: [0, [Validators.required, Validators.min(0.01), Validators.max(100000000)]] });
  async submit(): Promise<void> {
    this.attempted.set(true); this.form.markAllAsTouched(); if (this.form.invalid || this.busy()) return;
    this.busy.set(true); this.error.set('');
    try { const claim = await this.api.post<ClaimDetail>('claims', this.form.getRawValue()); await this.router.navigate(['/claims', claim.id]); }
    catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); }
  }
}
