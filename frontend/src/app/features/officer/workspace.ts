import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { ClaimsTable } from '../../shared/claims-table';
import { ClaimDetail, ClaimSummary, Page, STATUSES, friendlyError, label } from '../../shared/models';

@Component({ imports: [ReactiveFormsModule, ClaimsTable], template: `
  <div class="page-heading"><div><span class="eyebrow">CLAIMS OFFICER WORKSPACE</span><h1>Review. Assess. Resolve.</h1><p>Your incoming queue and assigned claims, together.</p></div><button class="btn btn-quiet" (click)="load()" [disabled]="busy()">Refresh workspace</button></div>
  <div class="kpi-grid two"><div class="kpi"><span class="kpi-label">Available to pick up</span><strong>{{ incoming()?.total ?? '—' }}</strong><small>Unassigned submitted claims</small></div><div class="kpi"><span class="kpi-label">Your assigned claims</span><strong>{{ assigned()?.total ?? '—' }}</strong><small>{{ filters.controls.status.value ? 'Matching the selected filter' : 'Across all lifecycle stages' }}</small></div></div>
  @if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
  <section class="panel"><header class="panel-heading"><div><h2>Claims workspace</h2><p>Pick up an incoming claim to access its information and begin review.</p></div><span class="pill-outline">Assignment protected</span></header>
  <div class="tabs" role="tablist"><button role="tab" [attr.aria-selected]="tab() === 'incoming'" [class.active]="tab() === 'incoming'" (click)="tab.set('incoming')">Incoming queue <span>{{ incoming()?.total ?? 0 }}</span></button><button role="tab" [attr.aria-selected]="tab() === 'assigned'" [class.active]="tab() === 'assigned'" (click)="tab.set('assigned')">My assigned claims <span>{{ assigned()?.total ?? 0 }}</span></button></div>
  @if (tab() === 'assigned') {<form class="filters" [formGroup]="filters" (ngSubmit)="loadAssigned(1)"><label class="search-field"><span class="sr-only">Search claim reference</span><input formControlName="search" placeholder="Search by claim reference…" /></label><label><span class="sr-only">Filter status</span><select formControlName="status"><option value="">All statuses</option>@for (s of statuses; track s) {<option [value]="s">{{ label(s) }}</option>}</select></label><button class="btn btn-quiet" type="submit">Apply</button></form>}
  @if (busy()) {<div class="loading" role="status"><span class="spinner"></span>Loading workspace…</div>}
  @else if (tab() === 'incoming' && incoming()) {<app-claims-table [data]="incoming()!" [incoming]="true" [busyId]="assigning()" (pick)="pick($event)" (pageChange)="loadIncoming($event)" />}
  @else if (assigned()) {<app-claims-table [data]="assigned()!" (pageChange)="loadAssigned($event)" />}
  </section><p class="footnote">Only your assigned claims can be assessed or progressed. Managers cannot override these rules.</p>
` })
export class OfficerWorkspace implements OnInit {
  private api = inject(ApiService); private router = inject(Router); private fb = inject(FormBuilder);
  readonly incoming = signal<Page<ClaimSummary> | null>(null); readonly assigned = signal<Page<ClaimSummary> | null>(null);
  readonly busy = signal(false); readonly assigning = signal(''); readonly error = signal(''); readonly tab = signal<'incoming' | 'assigned'>('incoming');
  readonly statuses = STATUSES; readonly label = label; readonly filters = this.fb.nonNullable.group({ search: '', status: '' });
  ngOnInit(): void { void this.load(); }
  async load(): Promise<void> { this.busy.set(true); this.error.set(''); try { const values = this.filters.getRawValue(); const [incoming, assigned] = await Promise.all([this.api.claims('unassigned'), this.api.claims('assigned', 1, values.status, values.search)]); this.incoming.set(incoming); this.assigned.set(assigned); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
  async loadIncoming(page: number): Promise<void> { this.busy.set(true); this.error.set(''); try { this.incoming.set(await this.api.claims('unassigned', page)); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
  async loadAssigned(page: number): Promise<void> { this.busy.set(true); this.error.set(''); try { const { status, search } = this.filters.getRawValue(); this.assigned.set(await this.api.claims('assigned', page, status, search)); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
  async pick(id: string): Promise<void> { if (this.assigning()) return; this.assigning.set(id); this.error.set(''); try { await this.api.post<ClaimDetail>(`claims/${id}/assign`, {}); await this.router.navigate(['/claims', id]); } catch (e) { const message = friendlyError(e); await this.load(); this.error.set(message); } finally { this.assigning.set(''); } }
}
