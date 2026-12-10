import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { ClaimSummary, Page, STATUSES, friendlyError, label } from '../../shared/models';
import { ClaimsTable } from '../../shared/claims-table';

@Component({ imports: [ReactiveFormsModule, RouterLink, ClaimsTable], template: `
  <div class="page-heading"><div><span class="eyebrow">YOUR CLAIMS, IN ONE PLACE</span><h1>My claims</h1><p>Welcome back, {{ firstName() }}. Stay informed at every step.</p></div><a class="btn btn-primary" routerLink="/claimant/new"><span aria-hidden="true">＋</span> Submit a claim</a></div>
  <div class="welcome-banner"><span class="banner-icon">h</span><div><h3>A little clarity goes a long way.</h3><p>Follow your claim, respond to information requests, and see every decision.</p></div><span class="banner-caption">TRANSPARENT BY DESIGN</span></div>
  @if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
  <section class="panel"><header class="panel-heading"><div><h2>Claim activity</h2><p>Only claims belonging to your account are shown.</p></div><button class="btn btn-quiet btn-small" (click)="load(page())" [disabled]="busy()">Refresh</button></header>
    <form class="filters" [formGroup]="filters" (ngSubmit)="load(1)"><label class="search-field"><span class="sr-only">Search claim reference</span><input formControlName="search" placeholder="Search by claim reference…" /></label><label><span class="sr-only">Filter status</span><select formControlName="status"><option value="">All statuses</option>@for (s of statuses; track s) {<option [value]="s">{{ label(s) }}</option>}</select></label><button class="btn btn-quiet" type="submit">Apply</button></form>
    @if (busy()) {<div class="loading" role="status"><span class="spinner"></span>Loading your claims…</div>}
    @else if (data()) {<app-claims-table [data]="data()!" (pageChange)="load($event)" />}
  </section><p class="footnote">Demo scenarios are synthetic. Supporting evidence is text-based in this prototype.</p>
` })
export class ClaimantDashboard implements OnInit {
  readonly auth = inject(AuthService); private api = inject(ApiService); private fb = inject(FormBuilder);
  readonly data = signal<Page<ClaimSummary> | null>(null); readonly busy = signal(false); readonly error = signal(''); readonly page = signal(1);
  readonly statuses = STATUSES; readonly label = label; readonly filters = this.fb.nonNullable.group({ search: '', status: '' });
  firstName(): string { return this.auth.user()?.name.split(' ')[0] || ''; }
  ngOnInit(): void { void this.load(); }
  async load(page = 1): Promise<void> { this.busy.set(true); this.error.set(''); this.page.set(page); try { const { status, search } = this.filters.getRawValue(); this.data.set(await this.api.claims('my', page, status, search)); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
}
