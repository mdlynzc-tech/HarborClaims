import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { LoginResponse, User } from '../shared/models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  readonly user = signal<User | null>(null);
  private accessToken: string | null = null;
  private expiresAt = 0;
  get token(): string | null { return this.expiresAt > Date.now() ? this.accessToken : null; }
  async login(email: string, password: string): Promise<User> {
    const result = await firstValueFrom(this.http.post<LoginResponse>('/api/auth/login', { email, password }));
    this.accessToken = result.accessToken;
    this.expiresAt = Date.parse(result.expiresAt);
    this.user.set(result.user);
    return result.user;
  }
  clear(): void { this.accessToken = null; this.expiresAt = 0; this.user.set(null); }
}
