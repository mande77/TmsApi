import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { environment } from '../../environments/environment';

import {
  Course,
  CourseDetail,
  PagedResponse
} from '../models/course.model';

@Injectable({
  providedIn: 'root'
})
export class CourseService {

  private http = inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiUrl}/courses`;

  getAll(
    page = 1,
    pageSize = 50
  ) {
    return this.http
      .get<PagedResponse<Course>>(
        this.baseUrl,
        {
          params: {
            page: page.toString(),
            pageSize: pageSize.toString()
          }
        }
      )
      .pipe(
        map(response => response.items)
      );
  }

  getById(id: number) {
    return this.http.get<CourseDetail>(
      `${this.baseUrl}/${id}`
    );
  }

  createCourse(course: {
    title: string;
    code: string;
    maxCapacity: number;
  }) {
    return this.http.post<Course>(
      this.baseUrl,
      course
    );
  }

  updateCourse(
    id: number,
    course: {
      title: string;
      code: string;
      maxCapacity: number;
    }
  ) {
    return this.http.put<Course>(
      `${this.baseUrl}/${id}`,
      course
    );
  }

  /**
   * Deletes a course. The server rejects with 409 Conflict when the course
   * still has enrollments; pass force=true to cascade-remove them too.
   */
  delete(id: number, force = false) {
    return this.http.delete<void>(`${this.baseUrl}/${id}`, {
      params: force ? { force: 'true' } : {},
    });
  }
}