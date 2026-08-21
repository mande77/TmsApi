import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';

export interface TmsUser {
  displayName: string;
  role: string;
}

export interface LoginRequest {
  username: string;
  password: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private http = inject(HttpClient);

  // Client-side session state container
  currentUser = signal<TmsUser | null>(null);

  private accessToken: string | null = null;

  hasRole(role: string): boolean {
    const user = this.currentUser();
    return user?.role === role || user?.role === 'Admin';
  }

  async login(credentials: LoginRequest): Promise<void> {
    // 1. Authenticate and get tokens
    const tokens = await firstValueFrom(
      this.http.post<{ accessToken: string; refreshToken: string }>(
        `${environment.apiUrl}/v1/auth/login`,
        credentials
      )
    );

    this.accessToken = tokens.accessToken;

    // 2. Fetch profile using the access token
    const user = await firstValueFrom(
      this.http.get<TmsUser>(`${environment.apiUrl}/v1/auth/me`, {
        headers: new HttpHeaders({ Authorization: `Bearer ${this.accessToken}` })
      })
    );

    this.currentUser.set(user);
  }

  logout(): void {
    this.accessToken = null;
    this.currentUser.set(null);
  }
}
