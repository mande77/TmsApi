import { Routes } from '@angular/router';
import { roleGuard } from './guards/role.guard';

export const routes: Routes = [
  // 1. Dashboards
  {
    path: 'student-dashboard',
    loadComponent: () =>
      import('./features/student-dashboard/student-dashboard.component')
        .then(m => m.StudentDashboardComponent),
  },
  {
    path: 'instructor-dashboard',
    loadComponent: () =>
      import('./features/instructor-dashboard/instructor-dashboard.component')
        .then(m => m.InstructorDashboardComponent),
    canActivate: [roleGuard('Instructor')],
  },
  {
    path: 'dashboard',
    redirectTo: 'student-dashboard',
    pathMatch: 'full',
  },

  // 2. Auth
  {
    path: 'login',
    loadComponent: () =>
      import('./features/login/login.component').then(m => m.LoginComponent),
  },
  {
    path: 'unauthorized',
    loadComponent: () =>
      import('./features/unauthorized/unauthorized.component')
        .then(m => m.UnauthorizedComponent),
  },

  // 3. Course Routes ('courses/new' before 'courses/:id')
  {
    path: 'courses/new',
    loadComponent: () =>
      import('./features/course-form/course-form.component')
        .then(m => m.CourseFormComponent),
    canActivate: [roleGuard('Instructor')],
  },
  {
    path: 'courses/:id/edit',
    loadComponent: () =>
      import('./features/course-form/course-form.component')
        .then(m => m.CourseFormComponent),
    canActivate: [roleGuard('Instructor')],
  },
  {
    path: 'courses/:id',
    loadComponent: () =>
      import('./features/course-detail/course-detail.component')
        .then(m => m.CourseDetailComponent),
  },

  // 4. Enrollment Routes
  {
    path: 'enroll',
    loadComponent: () =>
      import('./features/enrollment-form/enrollment-form.component')
        .then(m => m.EnrollmentFormComponent),
  },
  {
    path: 'enrollments',
    loadComponent: () =>
      import('./features/enrollment-list/enrollment-list.component')
        .then(m => m.EnrollmentListComponent),
  },
  {
    path: 'grade-submission',
    loadComponent: () =>
      import('./features/grade-submission/grade-submission.component')
        .then(m => m.GradeSubmissionComponent),
    canActivate: [roleGuard('Instructor')],
  },

  // 5. Default redirect
  {
    path: '',
    redirectTo: 'student-dashboard',
    pathMatch: 'full',
  },

  // 6. Wildcard
  {
    path: '**',
    redirectTo: 'student-dashboard',
  },
];