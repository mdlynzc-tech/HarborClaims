import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ClaimDetail, ClaimSummary, Page } from '../shared/models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  get<T>(path: string, params: Record<string, string | number> = {}): Promise<T> {
    return firstValueFrom(this.http.get<T>(`/api/${path}`, { params: new HttpParams({ fromObject: params }) }));
  }
  post<T>(path: string, body: unknown): Promise<T> { return firstValueFrom(this.http.post<T>(`/api/${path}`, body)); }
  claims(scope: string, page = 1, status = '', search = ''): Promise<Page<ClaimSummary>> {
    const path = scope === 'all' ? 'manager/claims' : `claims/${scope}`;
    return this.get(path, { page, pageSize: 10, ...(status ? { status } : {}), ...(search ? { search } : {}) });
  }
  detail(id: string): Promise<ClaimDetail> { return this.get(`claims/${id}`); }
}
