import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-unauthorized',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="unauthorized-page">
      <h2>Access Denied</h2>
      <p>You do not have permission to view this page.</p>
      <a routerLink="/student-dashboard">← Back to Dashboard</a>
    </div>
  `,
  styles: [`
    .unauthorized-page {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      min-height: 60vh;
      gap: 1rem;
      text-align: center;
    }
    h2 { color: #c0392b; }
    a { color: #2980b9; text-decoration: none; }
    a:hover { text-decoration: underline; }
  `]
})
export class UnauthorizedComponent {}
