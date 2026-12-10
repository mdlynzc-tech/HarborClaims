import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { ClaimSummary, Page, STATUSES, friendlyError, label } from '../../shared/models';
import { ClaimsTable } from '../../shared/claims-table';

@Component({ imports: [ReactiveFormsModule, ClaimsTable], template: `
<div class="page-heading"><div><span class="eyebrow">MANAGER CLAIMS REGISTER</span><h1>All claims</h1><p>Read-only visibility across every claimant and lifecycle stage.</p></div><span class="pill-outline">Manager access</span></div>
@if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
<section class="panel"><header class="panel-heading"><div><h2>Claims register</h2><p>Open a claim to view incident information, history and decisions.</p></div><button class="btn btn-quiet btn-small" (click)="load()">Refresh</button></header><form class="filters" [formGroup]="filters" (ngSubmit)="load(1)"><label class="search-field"><span class="sr-only">Search claim reference</span><input formControlName="search" placeholder="Search by claim reference…" /></label><label><span class="sr-only">Filter status</span><select formControlName="status"><option value="">All statuses</option>@for (s of statuses; track s) {<option [value]="s">{{ label(s) }}</option>}</select></label><button class="btn btn-quiet" type="submit">Apply</button></form>
@if (busy()) {<div class="loading" role="status"><span class="spinner"></span>Loading claims…</div>} @else if (data()) {<app-claims-table [data]="data()!" (pageChange)="load($event)" />}</section>
` })
export class ManagerClaims implements OnInit {
  private api = inject(ApiService); private fb = inject(FormBuilder); readonly busy = signal(false); readonly error = signal(''); readonly data = signal<Page<ClaimSummary> | null>(null); readonly statuses = STATUSES; readonly label = label; readonly filters = this.fb.nonNullable.group({ search: '', status: '' });
  ngOnInit(): void { void this.load(); }
  async load(page = 1): Promise<void> { this.busy.set(true); this.error.set(''); try { const { status, search } = this.filters.getRawValue(); this.data.set(await this.api.claims('all', page, status, search)); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
}
