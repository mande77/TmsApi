import { Component, inject, OnInit } from '@angular/core';
import { EnrollmentStore } from '../../store/enrollment.store';
import { LiveSyncService } from '../../services/live-sync.service';
import { AnalyticsChartComponent } from '../../ui/analytics-chart/analytics-chart.component';

@Component({
  selector: 'tms-instructor-dashboard',
  standalone: true,
  imports: [AnalyticsChartComponent],
  templateUrl: './instructor-dashboard.component.html',
  styleUrl: './instructor-dashboard.component.scss'
})
export class InstructorDashboardComponent implements OnInit {
  store = inject(EnrollmentStore);
  liveSync = inject(LiveSyncService);
  selectedCourseId = 1;

  liveState = this.liveSync.connectionState;

  ngOnInit() {
    this.store.loadEnrollments(this.selectedCourseId);

    // Real-time SignalR sync — status updates from other windows/clients
    // stream in over WebSockets and update the store instantly.
    this.store.listenForLiveUpdates(undefined);
  }
}
