import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-unauthorized',
  standalone: true,
  template: `
    <div class="unauthorized-page">
      <div class="unauth-icon">🚫</div>
      <h2>Access Denied</h2>
      <p>You don't have permission to view this page.</p>
      <div class="unauth-actions">
        <button class="btn-primary" (click)="goBack()">← Go Back</button>
        <button class="btn-secondary" (click)="goHome()">🏠 Dashboard</button>
      </div>
    </div>
  `,
  styles: [`
    .unauthorized-page {
      min-height: 70vh;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 1rem;
      text-align: center;
      padding: 2rem;
    }
    .unauth-icon { font-size: 4rem; }
    h2 { font-size: 1.75rem; color: #dc2626; }
    p  { color: #64748b; font-size: 1rem; }
    .unauth-actions { display: flex; gap: 0.75rem; margin-top: 0.5rem; flex-wrap: wrap; justify-content: center; }
  `]
})
export class UnauthorizedComponent {
  private router = inject(Router);
  private auth   = inject(AuthService);

  goBack()  { history.back(); }
  goHome()  {
    const user = this.auth.currentUser();
    if (user?.role === 'Admin' || user?.role === 'Instructor') {
      this.router.navigate(['/instructor-dashboard']);
    } else {
      this.router.navigate(['/student-dashboard']);
    }
  }
}
