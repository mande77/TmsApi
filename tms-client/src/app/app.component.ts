import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { EnrollmentStore } from './store/enrollment.store';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit {
  title = signal('tms-client');

  private readonly router = inject(Router);
  private readonly store = inject(EnrollmentStore);
  readonly auth = inject(AuthService);

  ngOnInit(): void {
    // 1. ነባሪ የኮርስ ID (ለምሳሌ courseId = 1) በመስጠት መረጃዎችን መጫን
    this.store.loadEnrollments(1);

    // 2. Real-time SignalR sync ማስነሳት
    this.store.listenForLiveUpdates(undefined);
  }

  onLogout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}