import {
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';

import { RouterLink } from '@angular/router';

import { CourseCardComponent } from '../../ui/course-card/course-card.component';

import { CourseService } from '../../services/course.service';
import { EnrollmentService } from '../../services/enrollment.service';

import { CourseStore, problemDetail } from '../../store/course.store';

import { Course } from '../../models/course.model';

@Component({
  selector: 'app-student-dashboard',
  standalone: true,

  imports: [
    CourseCardComponent,
    RouterLink
  ],

  templateUrl: './student-dashboard.component.html',
  styleUrl: './student-dashboard.component.scss',
})
export class StudentDashboardComponent {
  private enrollmentApi = inject(EnrollmentService);
  private courseApi = inject(CourseService);

  readonly store = inject(CourseStore);

  // Student Information
  studentName = signal('Liya Kebede');
  studentId = 1;
  earnedCredits = signal(45);

  selectedCourse = signal<Course | null>(null);
  enrollError = signal('');
  isEnrolling = signal(false);

  /** Id of the course awaiting delete confirmation (two-step inline confirm). */
  confirmDeleteId = signal<number | null>(null);

  graduationStatus = computed(() =>
    this.earnedCredits() >= 120
      ? 'Eligible for Graduation'
      : 'In Progress'
  );

  constructor() {
    this.store.loadCourses();
  }

  registerForClass() {
    this.earnedCredits.update(credits => credits + 3);
  }

  /**
   * Course Enrollment — the server rejects with 409 Conflict + RFC 7807
   * ProblemDetails when the course is at maximum capacity. The error
   * interceptor logs it; we surface the `detail` text to the UI.
   */
  handleEnroll(course: Course) {
    this.selectedCourse.set(course);
    this.enrollError.set('');
    this.isEnrolling.set(true);

    this.enrollmentApi
      .enrollStudent(course.id, this.studentId)
      .subscribe({
        next: () => {
          this.isEnrolling.set(false);
          this.earnedCredits.update(credits => credits + 3);
        },
        error: (err) => {
          this.isEnrolling.set(false);
          this.enrollError.set(problemDetail(err));
        },
      });
  }

  /**
   * Optimistic delete: remove instantly, restore from snapshot if the
   * server returns 409 Conflict (active enrollments).
   *
   * Two-step inline confirm: first click arms the button, a second click
   * within 3 seconds performs the delete.
   */
  handleDelete(course: Course) {
    if (this.confirmDeleteId() !== course.id) {
      this.confirmDeleteId.set(course.id);
      setTimeout(() => {
        if (this.confirmDeleteId() === course.id) {
          this.confirmDeleteId.set(null);
        }
      }, 3000);
      return;
    }

    this.confirmDeleteId.set(null);
    this.store.deleteCourse(course.id);
  }

  /** Force-delete a course whose first delete was rejected (409 — enrollments). */
  forceDelete(id: number) {
    this.store.deleteCourse(id, true);
  }

  dismissError() {
    this.enrollError.set('');
    this.store.clearError();
  }
}
