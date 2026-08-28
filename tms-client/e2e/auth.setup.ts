import { test as setup, expect } from '@playwright/test';

setup('authenticate as admin', async ({ page }) => {
  await page.goto('/login');

  // M10 & M12 baseline: LoginRequest uses email (with username fallback)
  await page
    .getByLabel(/email|username/i)
    .fill(
      process.env['TMS_ADMIN_EMAIL'] ??
        process.env['TMS_ADMIN_USER'] ??
        'admin@tms.local',
    );

  await page
    .getByLabel(/password/i)
    .fill(process.env['TMS_ADMIN_PASS'] ?? 'Admin@Password1');

  await page.getByRole('button', { name: /sign in/i }).click();

  // M9's InstructorDashboardComponent renders <h1>Instructor Command Center</h1>
  await expect(
    page.getByRole('heading', { name: /command center/i }),
  ).toBeVisible({ timeout: 10_000 });

  // Save the authenticated session for reuse across all E2E specs
  await page.context().storageState({ path: 'playwright/.auth/admin.json' });
});
