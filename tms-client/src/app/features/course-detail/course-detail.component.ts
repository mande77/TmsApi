import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CourseDetail } from '../../models/course.model';
import { CourseService } from '../../services/course.service';
import { CourseStore, problemDetail } from '../../store/course.store';

@Component({
  selector: 'app-course-detail',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './course-detail.component.html',
  styleUrl: './course-detail.component.scss'
})
export class CourseDetailComponent {
  private router = inject(Router);
  private api = inject(CourseService);
  private store = inject(CourseStore);

  id = input.required<string>();

  course = signal<CourseDetail | null>(null);
  isLoading = signal(true);
  errorMessage = signal('');
  isDeleting = signal(false);
  /** Two-step inline confirm state. */
  confirmDelete = signal(false);

  isFull = computed(() =>
    this.course() != null &&
    this.course()!.enrollmentCount >= this.course()!.maxCapacity
  );

  constructor() {
    effect(() => {
      const id = Number(this.id());
      if (!id) return;

      this.isLoading.set(true);
      this.errorMessage.set('');

      this.api.getById(id).subscribe({
        next: (course) => {
          this.course.set(course);
          this.isLoading.set(false);
        },
        error: (err) => {
          this.isLoading.set(false);
          this.errorMessage.set(problemDetail(err));
        },
      });
    });
  }

  /**
   * Optimistic delete: the CourseStore removes the entity instantly and
   * restores it from a snapshot if the server rejects with 409 Conflict
   * (active enrollments). We navigate back so the dashboard shows either
   * the removed card (success) or the restored card + error banner (rollback).
   */
  onDelete(): void {
    const course = this.course();
    if (!course) return;

    // First click arms the button, a second click within 3s deletes.
    if (!this.confirmDelete()) {
      this.confirmDelete.set(true);
      setTimeout(() => this.confirmDelete.set(false), 3000);
      return;
    }

    this.confirmDelete.set(false);
    this.isDeleting.set(true);
    this.store.deleteCourse(course.id);
    this.router.navigate(['/student-dashboard']);
  }
}
