import { Routes } from '@angular/router';
import { authGuard }  from './guards/auth.guard';
import { roleGuard }  from './guards/role.guard';

export const routes: Routes = [

  // ── Public ──────────────────────────────────────────────────────────────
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

  // ── Student (any authenticated user) ────────────────────────────────────
  {
    path: 'student-dashboard',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/student-dashboard/student-dashboard.component')
        .then(m => m.StudentDashboardComponent),
  },
  {
    path: 'courses/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/course-detail/course-detail.component')
        .then(m => m.CourseDetailComponent),
  },
  {
    path: 'enroll',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/enrollment-form/enrollment-form.component')
        .then(m => m.EnrollmentFormComponent),
  },
  {
    path: 'enrollments',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/enrollment-list/enrollment-list.component')
        .then(m => m.EnrollmentListComponent),
  },

  // ── Instructor / Admin only ──────────────────────────────────────────────
  {
    path: 'instructor-dashboard',
    canActivate: [authGuard, roleGuard('Instructor')],
    loadComponent: () =>
      import('./features/instructor-dashboard/instructor-dashboard.component')
        .then(m => m.InstructorDashboardComponent),
  },
  {
    path: 'courses/new',
    canActivate: [authGuard, roleGuard('Instructor')],
    loadComponent: () =>
      import('./features/course-form/course-form.component')
        .then(m => m.CourseFormComponent),
  },
  {
    path: 'courses/:id/edit',
    canActivate: [authGuard, roleGuard('Instructor')],
    loadComponent: () =>
      import('./features/course-form/course-form.component')
        .then(m => m.CourseFormComponent),
  },
  {
    path: 'grade-submission',
    canActivate: [authGuard, roleGuard('Instructor')],
    loadComponent: () =>
      import('./features/grade-submission/grade-submission.component')
        .then(m => m.GradeSubmissionComponent),
  },

  // ── Defaults ────────────────────────────────────────────────────────────
  { path: 'dashboard', redirectTo: 'student-dashboard', pathMatch: 'full' },
  { path: '',          redirectTo: 'login',             pathMatch: 'full' },
  { path: '**',        redirectTo: 'login' },
];
