import { chromium, expect } from "@playwright/test";
const b = await chromium.launch({
  channel: "msedge",
  args: ["--disable-gpu", "--disable-extensions"],
});
try {
  const p = await b.newPage({ viewport: { width: 375, height: 812 } });
  p.setDefaultTimeout(10000);
  p.setDefaultNavigationTimeout(45000);
  p.on("pageerror", (e) => console.error(e));
  await p.goto("http://127.0.0.1:5174/sign-in");
  await p.getByText("Explore demo", { exact: true }).click();
  const click = async (name) =>
    p.getByText(name, { exact: true }).first().click();
  const role = async (name) => {
    await p.getByLabel("Account and demo roles").click();
    await p.locator("dialog button").filter({ hasText: name }).first().click();
    await expect(p.locator(".hero")).toBeVisible();
  };
  const fits = async () =>
    expect(await p.evaluate(() => document.documentElement.scrollWidth)).toBe(
      375,
    );
  await click("Book appointment");
  await fits();
  await click("9:00 AM");
  await p.locator("textarea").fill("Demo appointment");
  await click("Review appointment");
  await click("Confirm booking");
  await expect(p.locator(".visit")).toHaveCount(3);
  await role("Priya Desai");
  await p.locator(".visit").filter({ hasText: "9:00 AM" }).first().click();
  await expect(p.locator("textarea")).toHaveCount(0);
  await click("Confirm visit");
  await role("Dr. Ananya");
  await p.locator(".visit").filter({ hasText: "9:00 AM" }).first().click();
  await p.locator("textarea").fill("Demo visit notes");
  await click("Save notes");
  await p.locator("input[type=file]").setInputFiles("public/people.jpg");
  await click("Complete visit");
  await role("Aarav");
  await click("Demo appointment");
  await expect(p.getByText("Demo visit notes")).toBeVisible();
  const file = p.waitForEvent("download");
  await click("people.jpg");
  expect((await file).suggestedFilename()).toBe("people.jpg");
  await role("Dhaval");
  await click("Manage");
  await fits();
  await click("Add account");
  await p.getByLabel("Name", { exact: true }).fill("Dr. Test");
  await p.getByRole("spinbutton").fill("600");
  await click("Save account");
  await expect(p.getByText("Dr. Test")).toBeVisible();
  console.log(
    "Booking, confirmation, notes, upload, completion, download and admin creation passed.",
  );
} finally {
  await b.close();
}
