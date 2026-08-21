import { Component, computed, effect, inject, input, signal } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CourseService } from '../../services/course.service';
import { problemDetail } from '../../store/course.store';

@Component({
  selector: 'app-course-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './course-form.component.html',
  styleUrl: './course-form.component.scss'
})
export class CourseFormComponent {
  private fb = inject(FormBuilder);
  private courseService = inject(CourseService);
  private router = inject(Router);

  /** Present when editing an existing course (route: /courses/:id/edit). */
  id = input<string | undefined>();

  isSubmitting = signal(false);
  isLoading = signal(false);
  errorMessage = signal('');

  isEditMode = computed(() => this.id() != null);

  courseForm = this.fb.nonNullable.group({
    title: [
      '',
      [
        Validators.required,
        Validators.minLength(5)
      ]
    ],
    code: [
      '',
      [
        Validators.required,
        Validators.pattern('^[A-Z]{3}-[0-9]{3}$')
      ]
    ],
    maxCapacity: [
      30,
      [
        Validators.required,
        Validators.min(1)
      ]
    ]
  });

  constructor() {
    effect(() => {
      const id = this.id();
      if (id == null) return;

      this.isLoading.set(true);
      this.courseService.getById(Number(id)).subscribe({
        next: (course) => {
          this.courseForm.patchValue({
            title: course.title,
            code: course.code,
            maxCapacity: course.maxCapacity,
          });
          this.isLoading.set(false);
        },
        error: (err) => {
          this.isLoading.set(false);
          this.errorMessage.set(problemDetail(err));
        },
      });
    });
  }

  onSubmit() {
    if (this.courseForm.invalid) {
      this.courseForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    const payload = this.courseForm.getRawValue();

    const request$ = this.isEditMode()
      ? this.courseService.updateCourse(Number(this.id()), payload)
      : this.courseService.createCourse(payload);

    request$.subscribe({
      next: (response) => {
        console.log('Course saved:', response);
        this.isSubmitting.set(false);
        this.router.navigate(['/courses', response.id]);
      },
      error: (err) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(problemDetail(err));
        console.error('Save Course Error:', err);
      }
    });
  }
}
