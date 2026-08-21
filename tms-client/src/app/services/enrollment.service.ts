import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

import { Enrollment } from '../models/enrollment.model';

@Injectable({
  providedIn: 'root'
})
export class EnrollmentService {

  private http = inject(HttpClient);

  // Backend API Base URL — resolved from environment (proxied in dev)
  private apiBaseUrl = `${environment.apiUrl}/courses`;

  /**
   * 1. ለአንድ የተወሰነ ኮርስ Enrollment-ዎችን በሙሉ ማምጫ
   * GET: /api/courses/{courseId}/enrollments
   */
  getAllByCourse(courseId: number): Observable<Enrollment[]> {
    return this.http.get<Enrollment[]>(
      `${this.apiBaseUrl}/${courseId}/enrollments`
    );
  }

  /**
   * 2. Enrollment Approve ማድረጊያ
   * POST: /api/courses/{courseId}/enrollments/{id}/approve
   */
  approve(courseId: number, id: number): Observable<void> {
    return this.http.post<void>(
      `${this.apiBaseUrl}/${courseId}/enrollments/${id}/approve`,
      {}
    );
  }

  /**
   * 3. Enrollment Reject ማድረጊያ
   * POST: /api/courses/{courseId}/enrollments/{id}/reject
   */
  reject(courseId: number, id: number): Observable<void> {
    return this.http.post<void>(
      `${this.apiBaseUrl}/${courseId}/enrollments/${id}/reject`,
      {}
    );
  }

  /**
   * 4. አዲስ ተማሪ መመዝገቢያ (Enroll)
   * POST: /api/courses/{courseId}/enrollments
   * The server rejects with 409 Conflict (RFC 7807 ProblemDetails)
   * when the course is at maximum capacity.
   */
  enrollStudent(courseId: number, studentId: number): Observable<Enrollment> {
    return this.http.post<Enrollment>(
      `${this.apiBaseUrl}/${courseId}/enrollments`,
      { studentId }
    );
  }
}
