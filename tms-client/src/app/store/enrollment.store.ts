import { computed, inject } from '@angular/core';
import {
  signalStore,
  withState,
  withComputed,
  withMethods,
  patchState
} from '@ngrx/signals';
import {
  withEntities,
  setAllEntities,
  updateEntity
} from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { pipe, concatMap, tap, catchError, EMPTY, switchMap } from 'rxjs';

import { EnrollmentService } from '../services/enrollment.service';
import { Enrollment } from '../models/enrollment.model';
import { LiveSyncService } from '../services/live-sync.service';

export const EnrollmentStore = signalStore(
  {
    providedIn: 'root'
  },

  // Normal state
  withState({
    isLoading: false,
    error: null as string | null
  }),

  // Enrollment collection
  withEntities<Enrollment>(),

  // Computed values
  withComputed((store) => ({
    pendingCount: computed(() =>
      store.entities()
        .filter(e => e.status === 'Pending')
        .length
    )
  })),

  // Actions / Methods
  withMethods(
    (
      store,
      api = inject(EnrollmentService),
      liveSync = inject(LiveSyncService)
    ) => ({

      // Real-time SignalR Sync Listener Method
      listenForLiveUpdates: rxMethod<void>(
        pipe(
          tap(() => liveSync.connect()),
          switchMap(() => liveSync.events$),
          tap((event) => {
            patchState(
              store,
              updateEntity({
                // SignalR string id ስለሚልክ ወደ number መለወጥ
                id: Number(event.id), 
                changes: { status: event.status }
              })
            );
          })
        )
      ),

      // Load enrollments from API
      loadEnrollments: rxMethod<number | undefined>(
        pipe(
          tap(() =>
            patchState(store, {
              isLoading: true,
              error: null
            })
          ),
          concatMap((courseId) => {
            const selectedCourseId = courseId ?? 1;
            return api.getAllByCourse(selectedCourseId).pipe(
              tap((rows) =>
                patchState(
                  store,
                  setAllEntities(rows),
                  { isLoading: false }
                )
              ),
              catchError((err) => {
                patchState(store, {
                  isLoading: false,
                  error: err.message ?? 'Failed to load enrollments'
                });
                return EMPTY;
              })
            );
          })
        )
      ),

      // Approve enrollment
      approveEnrollment: rxMethod<{ courseId: number; id: number }>(
        pipe(
          // Optimistic update
          tap(({ id }) =>
            patchState(
              store,
              updateEntity({
                id,
                changes: {
                  status: 'Approved'
                }
              })
            )
          ),
          concatMap(({ courseId, id }) =>
            api.approve(courseId, id).pipe(
              catchError((err) => {
                // Rollback on failure
                patchState(
                  store,
                  updateEntity({
                    id,
                    changes: {
                      status: 'Pending'
                    }
                  })
                );

                patchState(store, {
                  error: 'Approval failed'
                });

                return EMPTY;
              })
            )
          )
        )
      ),

      // Reject enrollment
      rejectEnrollment: rxMethod<{ courseId: number; id: number }>(
        pipe(
          // Optimistic update
          tap(({ id }) =>
            patchState(
              store,
              updateEntity({
                id,
                changes: {
                  status: 'Rejected'
                }
              })
            )
          ),
          concatMap(({ courseId, id }) =>
            api.reject(courseId, id).pipe(
              catchError((err) => {
                // Rollback on failure
                patchState(
                  store,
                  updateEntity({
                    id,
                    changes: {
                      status: 'Pending'
                    }
                  })
                );

                patchState(store, {
                  error: 'Rejection failed'
                });

                return EMPTY;
              })
            )
          )
        )
      )

    })
  )
);