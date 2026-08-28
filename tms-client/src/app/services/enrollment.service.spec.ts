import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  provideHttpClientTesting,
  HttpTestingController,
} from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { EnrollmentService } from './enrollment.service';
import { Enrollment } from '../models/enrollment.model';

describe('EnrollmentService', () => {
  let httpMock: HttpTestingController;
  let service: EnrollmentService;

  const mockEnrollments: Enrollment[] = [
    {
      id: 1,
      studentId: 11,
      studentName: 'Abeba',
      courseId: 101,
      courseName: 'Intro to CS',
      status: 'Pending',
      enrolledAt: '2026-08-12T10:00:00Z',
    },
    {
      id: 2,
      studentId: 12,
      studentName: 'Kebede',
      courseId: 102,
      courseName: 'Data Structures',
      status: 'Approved',
      enrolledAt: '2026-08-12T10:05:00Z',
    },
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    httpMock = TestBed.inject(HttpTestingController);
    service = TestBed.inject(EnrollmentService);
  });

  afterEach(() => httpMock.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('getAllByCourse(courseId) issues GET /api/courses/{id}/enrollments and maps the response', async () => {
    const result = firstValueFrom(service.getAllByCourse(101));

    const req = httpMock.expectOne((r) =>
      r.url.includes('/courses/101/enrollments'),
    );
    expect(req.request.method).toBe('GET');
    req.flush(mockEnrollments);

    const enrollments = await result;
    expect(enrollments).toHaveLength(2);
    expect(enrollments[0].courseName).toBe('Intro to CS');
    expect(enrollments[1].status).toBe('Approved');
  });

  it('approve(courseId, id) issues POST /api/courses/{courseId}/enrollments/{id}/approve', async () => {
    const result = firstValueFrom(service.approve(101, 1));

    const req = httpMock.expectOne((r) =>
      r.url.includes('/courses/101/enrollments/1/approve'),
    );
    expect(req.request.method).toBe('POST');
    req.flush(null);

    // approve returns void — resolves without error
    await expect(result).resolves.toBeNull();
  });

  it('getAllByCourse() returns empty array when API returns empty', async () => {
    const result = firstValueFrom(service.getAllByCourse(999));

    const req = httpMock.expectOne((r) =>
      r.url.includes('/courses/999/enrollments'),
    );
    req.flush([]);

    const enrollments = await result;
    expect(enrollments).toHaveLength(0);
  });

  it('enrollStudent(courseId, studentId) issues POST /api/courses/{id}/enrollments', async () => {
    const newEnrollment: Enrollment = {
      id: 5,
      studentId: 20,
      studentName: 'Dawit',
      courseId: 101,
      courseName: 'Intro to CS',
      status: 'Pending',
      enrolledAt: '2026-08-28T10:00:00Z',
    };

    const result = firstValueFrom(service.enrollStudent(101, 20));

    const req = httpMock.expectOne(
      (r) =>
        r.url.includes('/courses/101/enrollments') &&
        !r.url.includes('/approve') &&
        !r.url.includes('/reject'),
    );
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ studentId: 20 });
    req.flush(newEnrollment);

    const enrolled = await result;
    expect(enrolled.studentId).toBe(20);
    expect(enrolled.status).toBe('Pending');
  });
});
