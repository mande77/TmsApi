import { Routes } from '@angular/router';

export const routes: Routes = [
  // 1. Dashboards (ሁለቱም Student እና Instructor ተካተዋል)
  {
    path: 'student-dashboard',
    loadComponent: () =>
      import(
        './features/student-dashboard/student-dashboard.component'
      ).then(m => m.StudentDashboardComponent),
  },
  {
    path: 'instructor-dashboard',
    loadComponent: () =>
      import(
        './features/instructor-dashboard/instructor-dashboard.component'
      ).then(m => m.InstructorDashboardComponent),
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
      import('./features/login/login.component').then(
        m => m.LoginComponent
      ),
  },

  // 3. Specific Course Routes ('courses/new' ከ 'courses/:id' በፊት መሆን አለበት)
  {
    path: 'courses/new',
    loadComponent: () =>
      import('./features/course-form/course-form.component').then(
        m => m.CourseFormComponent
      ),
  },
  {
    path: 'courses/:id/edit',
    loadComponent: () =>
      import('./features/course-form/course-form.component').then(
        m => m.CourseFormComponent
      ),
  },
  {
    path: 'courses/:id',
    loadComponent: () =>
      import('./features/course-detail/course-detail.component').then(
        m => m.CourseDetailComponent
      ),
  },
  

  // 4. Enrollment Routes
  {
    path: 'enroll',
    loadComponent: () =>
      import(
        './features/enrollment-form/enrollment-form.component'
      ).then(m => m.EnrollmentFormComponent),
  },
  {
    path: 'enrollments',
    loadComponent: () =>
      import(
        './features/enrollment-list/enrollment-list.component'
      ).then(m => m.EnrollmentListComponent),
  },
{
  path: 'grade-submission',
  loadComponent: () =>
    import('./features/grade-submission/grade-submission.component')
      .then(m => m.GradeSubmissionComponent),
},

  // 5. Default Redirect (ባዶ URL ሲሆን ወደ student-dashboard ይወስዳል)
  {
    path: '',
    redirectTo: 'student-dashboard',
    pathMatch: 'full',
  },

  // 6. Wildcard Route (የሌለ URL ሲፃፍ ወደ student-dashboard ይመራል)
  {
    path: '**',
    redirectTo: 'student-dashboard',
  },
];