import {
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';

import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';

import { CourseService } from '../../services/course.service';
import { EnrollmentService } from '../../services/enrollment.service';
import { problemDetail } from '../../store/course.store';

@Component({
  selector: 'app-enrollment-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './enrollment-form.component.html',
  styleUrl: './enrollment-form.component.scss',
})
export class EnrollmentFormComponent {

  private fb = inject(FormBuilder);
  private courseApi = inject(CourseService);
  private enrollmentApi = inject(EnrollmentService);

  courses = signal<{ id: number; code: string; title: string }[]>([]);
  isLoadingCourses = signal(true);
  isSubmitting = signal(false);
  errorMessage = signal('');
  successMessage = signal('');

  /** Whether the chosen course is already at capacity (informational only —
   *  the server is the source of truth and rejects with 409 ProblemDetails). */
  selectedCourseFull = computed(() => {
    const courseId = Number(this.form.controls.courseId.value);
    const course = this.courses().find(c => c.id === courseId);
    return course ? this.capacityByCourse[courseId] >= this.maxByCourse[courseId] : false;
  });

  // Track capacity info per course id (from the catalog response).
  private capacityByCourse: Record<number, number> = {};
  private maxByCourse: Record<number, number> = {};

  form = this.fb.nonNullable.group({
    studentId: [
      'STU-0001',
      [
        Validators.required,
        Validators.pattern('^STU-[0-9]{4}$'),
      ],
    ],
    courseId: [
      '',
      Validators.required,
    ],
    term: [
      'Fall 2026',
      Validators.required,
    ],
    notes: [''],
  });

  constructor() {
    this.courseApi.getAll().subscribe({
      next: (rows) => {
        this.courses.set(rows.map(r => ({ id: r.id, code: r.code, title: r.title })));
        rows.forEach(r => {
          this.capacityByCourse[r.id] = r.enrollmentCount;
          this.maxByCourse[r.id] = r.maxCapacity;
        });
        if (rows.length > 0) {
          this.form.controls.courseId.setValue(String(rows[0].id));
        }
        this.isLoadingCourses.set(false);
      },
      error: (err) => {
        this.isLoadingCourses.set(false);
        this.errorMessage.set(problemDetail(err));
      },
    });
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const { studentId, courseId, notes } = this.form.getRawValue();

    // STU-0001 → 1 (the API expects a numeric StudentId)
    const numericStudentId = Number(studentId.replace(/\D/g, ''));

    this.enrollmentApi
      .enrollStudent(Number(courseId), numericStudentId)
      .subscribe({
        next: (enrollment) => {
          this.isSubmitting.set(false);
          this.successMessage.set(
            `Enrollment submitted successfully! (ID ${enrollment.id}, status: ${enrollment.status})`
          );
          console.log('Enrollment created:', enrollment);
        },
        error: (err) => {
          this.isSubmitting.set(false);
          this.errorMessage.set(problemDetail(err));
          console.error('Enrollment Error:', err);
        },
      });
  }
}
