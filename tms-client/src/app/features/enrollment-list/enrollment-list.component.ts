import { Component, viewChild, effect, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common'; // 👈 DatePipe እና የካሌንደር ፎርማቶች እንዲሰሩ
import { MatTableModule, MatTableDataSource } from '@angular/material/table';
import { MatPaginatorModule, MatPaginator } from '@angular/material/paginator';
import { MatSortModule, MatSort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { EnrollmentStore } from '../../store/enrollment.store';
import { Enrollment } from '../../models/enrollment.model';

@Component({
  selector: 'tms-enrollment-list',
  standalone: true,
  imports: [
    CommonModule, // 👈 ተጨምሯል
    MatTableModule, 
    MatPaginatorModule, 
    MatSortModule, 
    MatButtonModule, 
    MatChipsModule
  ],
  templateUrl: './enrollment-list.component.html',
  styleUrls: ['./enrollment-list.component.scss']
})
export class EnrollmentListComponent implements OnInit {
  store = inject(EnrollmentStore);
  
  selectedCourseId = 1; 

  // ✅ 1. የ Column ስሞች ከ API JSON keys ጋር እንዲመሳሰሉ ተቀይረዋል
  displayedColumns = ['id', 'studentId', 'courseId', 'status', 'enrolledAt', 'actions'];
  dataSource = new MatTableDataSource<Enrollment>();

  readonly paginator = viewChild(MatPaginator);
  readonly sort = viewChild(MatSort);

  constructor() {
    effect(() => {
      this.dataSource.data = this.store.entities();
    });

    effect(() => {
      const paginatorRef = this.paginator();
      const sortRef = this.sort();

      if (paginatorRef) {
        this.dataSource.paginator = paginatorRef;
      }
      if (sortRef) {
        this.dataSource.sort = sortRef;
      }
    });
  }

  ngOnInit(): void {
    this.store.loadEnrollments(this.selectedCourseId);
  }

  onApprove(enrollmentId: number): void {
    this.store.approveEnrollment({ 
      courseId: this.selectedCourseId, 
      id: enrollmentId 
    });
  }

  onReject(enrollmentId: number): void {
    this.store.rejectEnrollment({ 
      courseId: this.selectedCourseId, 
      id: enrollmentId 
    });
  }
}