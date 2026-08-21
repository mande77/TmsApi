import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Course } from '../../models/course.model';

@Component({
  selector: 'tms-course-card',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './course-card.component.html',
  styleUrl: './course-card.component.scss'
})
export class CourseCardComponent {
  course = input.required<Course>();

  /** When true, shows the Delete button (instructor view). */
  canDelete = input(false);

  /** When true, the Enroll button is disabled (course is at capacity). */
  isFull = computed(() =>
    this.course().enrollmentCount >= this.course().maxCapacity
  );

  /** When true, the Delete button asks for a second click to confirm. */
  confirmingDelete = input(false);

  enrollClicked = output<Course>();
  deleteClicked = output<Course>();
}
