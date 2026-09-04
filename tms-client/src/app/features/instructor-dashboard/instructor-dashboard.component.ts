import { Component, computed, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EnrollmentStore } from '../../store/enrollment.store';
import { LiveSyncService } from '../../services/live-sync.service';
import { AnalyticsChartComponent } from '../../ui/analytics-chart/analytics-chart.component';
import { EnrollmentListComponent } from '../enrollment-list/enrollment-list.component';

@Component({
  selector: 'tms-instructor-dashboard',
  standalone: true,
  imports: [AnalyticsChartComponent, EnrollmentListComponent, RouterLink],
  templateUrl: './instructor-dashboard.component.html',
  styleUrl: './instructor-dashboard.component.scss',
})
export class InstructorDashboardComponent implements OnInit {
  store     = inject(EnrollmentStore);
  liveSync  = inject(LiveSyncService);

  approvedCount = computed(() =>
    this.store.entities().filter(e => e.status === 'Approved').length
  );
  rejectedCount = computed(() =>
    this.store.entities().filter(e => e.status === 'Rejected').length
  );

  /** Expose live-sync connection state to the template */
  connectionState = this.liveSync.connectionState;

  ngOnInit() {
    this.store.loadEnrollments(1);
    this.store.listenForLiveUpdates(undefined);
  }
}
