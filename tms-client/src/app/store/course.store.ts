import { inject } from '@angular/core';
import {
  patchState,
  signalStore,
  withMethods,
  withState,
} from '@ngrx/signals';
import { removeEntity, setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EMPTY, pipe, switchMap, tap } from 'rxjs';
import { catchError } from 'rxjs/operators';

import { Course } from '../models/course.model';
import { CourseService } from '../services/course.service';

/** Extract the RFC 7807 `detail` property from an HTTP error body. */
export function problemDetail(err: unknown): string {
  const e = err as { error?: { detail?: string }; message?: string };
  return e?.error?.detail ?? e?.message ?? 'A system error occurred. Please try again.';
}

export const CourseStore = signalStore(
  { providedIn: 'root' },
  withState({
    isLoading: false,
    error: null as string | null,
    /** Id of the course whose delete was rejected (rollback happened). */
    failedDeleteId: null as number | null,
  }),
  withEntities<Course>(),

  // Loading is defined first so deleteCourse can re-sync the catalog.
  withMethods((store, svc = inject(CourseService)) => ({
    loadCourses: rxMethod<void>(
      pipe(
        tap(() =>
          patchState(store, { isLoading: true, error: null })
        ),
        switchMap(() =>
          svc.getAll().pipe(
            tap((rows) =>
              patchState(store, setAllEntities(rows), { isLoading: false })
            ),
            catchError((err) => {
              patchState(store, {
                isLoading: false,
                error: problemDetail(err),
              });
              return EMPTY;
            })
          )
        )
      )
    ),

    clearError() {
      patchState(store, { error: null, failedDeleteId: null });
    },
  })),

  withMethods((store, svc = inject(CourseService)) => ({
    /**
     * Optimistic UI deletion with automatic snapshot rollback.
     *
     * 1. Snapshot entities BEFORE mutating local state (execution order matters —
     *    a snapshot taken after `removeEntity` would already be missing the item).
     * 2. Remove the entity instantly for immediate visual feedback.
     * 3. Dispatch the DELETE to the backend.
     * 4. If the server rejects (409 Conflict — active enrollments), restore the
     *    snapshot so the card reappears seamlessly.
     *
     * Pass `force = true` to cascade-delete the course's enrollments too
     * (DELETE /api/courses/{id}?force=true).
     */
    deleteCourse(id: number, force = false) {
      // 1. Take snapshot of current entities BEFORE mutating local state
      const previousSnapshot = store.entities();

      // 2. Instant visual feedback — remove entity immediately from local UI
      patchState(store, removeEntity(id));

      // 3. Dispatch API call to backend server
      svc.delete(id, force)
        .pipe(
          catchError((err) => {
            // 4. Server rejected request — restore previous snapshot
            //    and surface the RFC 7807 detail message
            patchState(store, setAllEntities(previousSnapshot));
            patchState(store, { error: problemDetail(err), failedDeleteId: id });
            return EMPTY;
          })
        )
        .subscribe({
          next: () => {
            patchState(store, { error: null, failedDeleteId: null });
            // Re-sync from the server so the catalog stays authoritative
            // (covers force deletes and deletes initiated from the detail page).
            store.loadCourses();
          },
        });
    },
  }))
);
