import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, SlicePipe } from '@angular/common';
import { ApiService } from '../../core/api.service';
import { Audit, Page, friendlyError, label } from '../../shared/models';

@Component({ imports: [DatePipe, SlicePipe], template: `
<div class="page-heading"><div><span class="eyebrow">ACCOUNTABILITY BY DESIGN</span><h1>Audit trail</h1><p>An append-only record of authentication and important claim actions.</p></div><button class="btn btn-quiet" (click)="load()" [disabled]="busy()">Refresh audit</button></div>
@if (error()) {<div class="alert alert-error" role="alert">{{ error() }}</div>}
<section class="panel"><header class="panel-heading"><div><h2>Recent activity</h2><p>No passwords or access tokens are recorded.</p></div><span class="pill-outline">Immutable through the API</span></header>
@if (busy()) {<div class="loading" role="status"><span class="spinner"></span>Loading audit records…</div>} @else if (data(); as d) {
<div class="table-scroll"><table class="audit-table"><thead><tr><th>Time</th><th>Actor</th><th>Action</th><th>Entity</th><th>Details</th></tr></thead><tbody>@for (row of d.items; track row.id) {<tr><td class="nowrap">{{ row.timestamp | date:'dd MMM yyyy' }}<small>{{ row.timestamp | date:'HH:mm:ss' }} local</small></td><td>{{ row.actorName || 'System / unauthenticated' }}</td><td><span class="audit-action">{{ label(row.action) }}</span></td><td>{{ row.entityType }}<small class="ref" [title]="row.entityId">{{ row.entityId | slice:0:8 }}</small></td><td>{{ row.details }}</td></tr>} @empty {<tr><td colspan="5"><div class="empty">No audit records yet.</div></td></tr>}</tbody></table></div>
<div class="pagination"><span>{{ d.total }} records · page {{ d.pageNumber }} of {{ pages() }}</span><div><button class="btn btn-quiet btn-small" [disabled]="d.pageNumber <= 1" (click)="load(d.pageNumber - 1)">Previous</button><button class="btn btn-quiet btn-small" [disabled]="d.pageNumber >= pages()" (click)="load(d.pageNumber + 1)">Next</button></div></div>
}</section><p class="footnote">Records cannot be modified through application endpoints. This is not a tamper-proof external audit store.</p>
` })
export class ManagerAudit implements OnInit {
  private api = inject(ApiService); readonly busy = signal(false); readonly error = signal(''); readonly data = signal<Page<Audit> | null>(null); readonly label = label;
  ngOnInit(): void { void this.load(); }
  pages(): number { const d = this.data(); return d ? Math.max(1, Math.ceil(d.total / d.pageSize)) : 1; }
  async load(page = 1): Promise<void> { this.busy.set(true); this.error.set(''); try { this.data.set(await this.api.get<Page<Audit>>('audit', { page, pageSize: 15 })); } catch (e) { this.error.set(friendlyError(e)); } finally { this.busy.set(false); } }
}
