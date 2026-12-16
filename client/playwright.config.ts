import { randomBytes } from 'node:crypto';
import { defineConfig, devices } from '@playwright/test';
// Test-only passwords are generated for this run and passed to the disposable host.
process.env['FUEL_E2E_ADMIN_PASSWORD'] ??= randomBytes(24).toString('hex');
process.env['FUEL_E2E_GUEST_PASSWORD'] ??= randomBytes(24).toString('hex');
export default defineConfig({
  testDir: './e2e',
  fullyParallel: false,
  workers: 1,
  timeout: 45_000,
  use: { baseURL: 'http://127.0.0.1:4201', trace: 'retain-on-failure' },
  projects: [
    {
      name: 'chromium',
      use: {
        ...devices['Desktop Chrome'],
        launchOptions: process.env['PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH']
          ? {
              executablePath: process.env['PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH'],
              args: ['--no-sandbox', '--no-zygote'],
            }
          : {},
      },
    },
  ],
  webServer: [
    {
      command: `"${process.env['DOTNET_PATH'] || 'dotnet'}" run --project ../tests/Host/FuelQuality.TestHost.csproj -- --urls http://127.0.0.1:5140`,
      url: 'http://127.0.0.1:5140/api/fuel-grades',
      stdout: 'pipe',
      reuseExistingServer: false,
      timeout: 180_000,
    },
    {
      command: 'npx ng serve --host 127.0.0.1 --port 4201 --proxy-config proxy.e2e.json',
      url: 'http://127.0.0.1:4201',
      reuseExistingServer: false,
      timeout: 120_000,
    },
  ],
});
