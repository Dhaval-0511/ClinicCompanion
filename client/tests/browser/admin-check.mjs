import { chromium, expect } from "@playwright/test";
const password = process.env.Seed__Password;
if (!password) throw Error("Run via server/dev.ps1 web-env");
const browser = await chromium.launch({
  channel: "msedge",
  args: ["--disable-gpu", "--disable-extensions"],
});
try {
  const page = await browser.newPage({
    viewport: { width: 1280, height: 820 },
  });
  const failed = [];
  page.on("pageerror", (e) => failed.push(e.message));
  page.setDefaultTimeout(8000);
  await page.goto("http://127.0.0.1:5173/sign-in");
  await page.fill("#email", "admin@example.test");
  await page.fill("#password", password);
  const submit = async () => {
    const pending = page.waitForResponse((r) =>
      r.url().endsWith("/auth/login"),
    );
    await page.locator("form .btn").click();
    return pending;
  };
  let result = await submit();
  if (result.status() === 429) {
    await new Promise((resolve) => setTimeout(resolve, 61000));
    result = await submit();
  }
  expect(result.ok()).toBeTruthy();
  await page.getByText("Manage", { exact: true }).click();
  await expect(
    page.getByText("Dr. Ananya Shah", { exact: true }),
  ).toBeVisible();
  await page.getByRole("button", { name: "Hours" }).first().click();
  await expect(page.locator("dialog").getByText("Add hours")).toBeVisible();
  async function checkLayout() {
    for (const width of [320, 390, 768, 970, 1121, 1440]) {
      await page.setViewportSize({ width, height: 760 });
      expect(
        await page.evaluate(() =>
          Math.max(
            document.documentElement.scrollWidth,
            ...[...document.querySelectorAll("dialog[open]")].map((d) =>
              d.scrollWidth > d.clientWidth + 1 ? innerWidth + 1 : 0,
            ),
          ),
        ),
      ).toBe(width);
    }
  }
  await checkLayout();
  await page.getByRole("button", { name: "Close" }).click();
  for (const tab of ["Patients", "Users", "Specialties", "Deleted", "Logs"]) {
    const response = page.waitForResponse((r) =>
      r.url().includes(
        "/api/v1/" +
          ({
            Specialties: "specializations",
            Deleted: "admin/deleted",
            Logs: "admin/logs",
          }[tab] ?? tab.toLowerCase()),
      ),
    );
    await page.getByRole("button", { name: tab, exact: true }).click();
    expect((await response).ok()).toBeTruthy();
    await expect(page.locator(".tools .btn")).toHaveText(tab);
    await checkLayout();
  }
  await page.setViewportSize({ width: 360, height: 800 });
  await expect(page.getByText("Clinic management")).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(
    360,
  );
  await page.getByLabel("Account", { exact: true }).click();
  await page.getByText("Sign out", { exact: true }).click();
  await expect(page.locator("#email")).toBeVisible();
  expect(failed).toEqual([]);
  console.log(
    "Admin login, schedule dialog, management tabs and sign-out passed",
  );
} finally {
  await browser.close();
}
