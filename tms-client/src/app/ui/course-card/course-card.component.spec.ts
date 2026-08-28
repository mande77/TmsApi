import { TestBed } from '@angular/core/testing';
import { ComponentFixture } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CourseCardComponent } from './course-card.component';
import { Course } from '../../models/course.model';

describe('CourseCardComponent', () => {
  const mockCourse: Course = {
    id: 1,
    code: 'CSE-101',
    title: 'Advanced Web Dev',
    maxCapacity: 30,
    enrollmentCount: 12,
  };

  const fullCourse: Course = {
    id: 2,
    code: 'CSE-102',
    title: 'Full Course',
    maxCapacity: 10,
    enrollmentCount: 10,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([])],
    });
  });

  it('should display the course title', async () => {
    const fixture: ComponentFixture<CourseCardComponent> =
      TestBed.createComponent(CourseCardComponent);

    fixture.componentRef.setInput('course', mockCourse);
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Advanced Web Dev');
  });

  it('should display the course code', async () => {
    const fixture = TestBed.createComponent(CourseCardComponent);
    fixture.componentRef.setInput('course', mockCourse);
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('CSE-101');
  });

  it('should emit enrollClicked event when Enroll button is clicked', async () => {
    const fixture = TestBed.createComponent(CourseCardComponent);
    const component = fixture.componentInstance;

    fixture.componentRef.setInput('course', mockCourse);
    await fixture.whenStable();

    let emittedCourse: Course | null = null;
    component.enrollClicked.subscribe((c: Course) => (emittedCourse = c));

    const button = fixture.nativeElement.querySelector(
      'button',
    ) as HTMLButtonElement;
    button.click();
    await fixture.whenStable();

    expect(emittedCourse).toBeTruthy();
    expect((emittedCourse as unknown as Course).title).toBe('Advanced Web Dev');
  });

  it('should show "Full" text on button when course is at capacity', async () => {
    const fixture = TestBed.createComponent(CourseCardComponent);
    fixture.componentRef.setInput('course', fullCourse);
    await fixture.whenStable();

    const button = fixture.nativeElement.querySelector(
      'button',
    ) as HTMLButtonElement;
    expect(button.textContent?.trim()).toBe('Full');
  });

  it('should show "Enroll" text on button when course has space', async () => {
    const fixture = TestBed.createComponent(CourseCardComponent);
    fixture.componentRef.setInput('course', mockCourse);
    await fixture.whenStable();

    const button = fixture.nativeElement.querySelector(
      'button',
    ) as HTMLButtonElement;
    expect(button.textContent?.trim()).toBe('Enroll');
  });
});
