import { Component, input, output } from '@angular/core';
import { CurrencyPipe, DatePipe, SlicePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ClaimSummary, Page } from './models';
import { StatusBadge } from './status-badge';

@Component({
  selector: 'app-claims-table', imports: [CurrencyPipe, DatePipe, SlicePipe, RouterLink, StatusBadge],
  template: `
    <div class="table-scroll"><table class="claims-table"><thead><tr><th>Claim reference</th><th>Type / market</th><th>Submitted</th><th>Estimated amount</th><th>Status</th><th><span class="sr-only">Action</span></th></tr></thead><tbody>
    @for (c of data().items; track c.id) {
      <tr><td><span class="ref" [title]="c.claimReference">{{ c.claimReference | slice:0:20 }}…</span><small>{{ c.assignedOfficerName || 'Unassigned' }}</small></td>
      <td><span class="type-icon">{{ c.claimType === 'Motor' ? 'M' : 'P' }}</span>{{ c.claimType }}<small>{{ c.marketCode === 'SG' ? 'Singapore' : 'Australia' }}</small></td>
      <td>{{ c.createdAt | date:'dd MMM yyyy' }}<small>{{ c.createdAt | date:'HH:mm' }} local</small></td>
      <td class="amount">{{ c.estimatedClaimAmount | currency:c.currencyCode:'code':'1.2-2' }}</td><td><app-status [status]="c.status" /></td>
      <td class="action-cell">@if (incoming()) {<button class="btn btn-small" [disabled]="!!busyId()" (click)="pick.emit(c.id)">{{ busyId() === c.id ? 'Assigning…' : 'Pick up' }}</button>}
      @else {<a class="text-link" [routerLink]="['/claims', c.id]">View claim <span aria-hidden="true">↗</span></a>}</td></tr>
    } @empty {<tr><td colspan="6"><div class="empty"><span class="empty-icon">—</span><h3>No claims here yet</h3><p>{{ incoming() ? 'There are no unassigned claims available.' : 'Try another filter or submit a new claim.' }}</p></div></td></tr>}
    </tbody></table></div>
    <div class="pagination"><span>{{ data().total }} claims · page {{ data().pageNumber }} of {{ pages() }}</span><div><button class="btn btn-quiet btn-small" [disabled]="data().pageNumber <= 1" (click)="pageChange.emit(data().pageNumber - 1)">Previous</button><button class="btn btn-quiet btn-small" [disabled]="data().pageNumber >= pages()" (click)="pageChange.emit(data().pageNumber + 1)">Next</button></div></div>
  `
})
export class ClaimsTable {
  readonly data = input.required<Page<ClaimSummary>>(); readonly incoming = input(false); readonly busyId = input('');
  readonly pick = output<string>(); readonly pageChange = output<number>();
  pages(): number { return Math.max(1, Math.ceil(this.data().total / this.data().pageSize)); }
}
