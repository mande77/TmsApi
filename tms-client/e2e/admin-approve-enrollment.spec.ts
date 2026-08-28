import { test, expect } from '@playwright/test';

test('admin approves a pending enrollment', async ({ page }) => {
  await page.goto('/dashboard');

  // M9's InstructorDashboardComponent renders this heading
  await expect(
    page.getByRole('heading', { name: /command center/i }),
  ).toBeVisible({ timeout: 10_000 });

  // M9's EnrollmentListComponent renders an Approve button per Pending row
  const firstApprove = page.getByRole('button', { name: /approve/i }).first();
  await firstApprove.click();

  // Optimistic update from M9's EnrollmentStore flips the status badge instantly
  await expect(page.getByText('Approved').first()).toBeVisible({
    timeout: 5_000,
  });
});

test('course catalog loads on student dashboard', async ({ page }) => {
  await page.goto('/student-dashboard');

  // Courses should render from the TMS API
  await expect(page.locator('tms-course-card').first()).toBeVisible({
    timeout: 10_000,
  });
});
