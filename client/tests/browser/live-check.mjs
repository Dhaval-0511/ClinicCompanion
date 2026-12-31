import { chromium, expect } from "@playwright/test";
const browser = await chromium.launch({
  channel: "msedge",
  args: [
    "--disable-gpu",
    "--disable-extensions",
    "--disable-background-networking",
  ],
});
const page = await browser.newPage({ viewport: { width: 390, height: 840 } });
const key = process.env.Seed__Password;
if (!key) throw Error("Run via server/dev.ps1 web-env");
const name = "Browser " + Date.now();
const email = name.replace(" ", "") + "@example.test";
const click = (label) => page.getByText(label, { exact: true }).first().click();
const fill = (field, value) => page.locator("#" + field).fill(value);
async function signout() {
  await page.getByLabel("Account", { exact: true }).click();
  await Promise.all([
    page.waitForResponse((r) => r.url().endsWith("/auth/logout")),
    click("Sign out"),
  ]);
}
async function login(address) {
  await fill("email", address);
  await fill("password", key);
  const submit = async () => {
    const pending = page.waitForResponse((r) =>
      r.url().endsWith("/auth/login"),
    );
    await page.locator("form .btn").click();
    return pending;
  };
  let response = await submit();
  if (response.status() === 429) {
    await page.waitForTimeout(61000);
    response = await submit();
  }
  expect(response.ok()).toBeTruthy();
  await page.waitForSelector(".hero");
}
page.on("pageerror", (e) => console.error(e.message));
page.on("response", (r) => {
  if (r.status() >= 400) console.error(new URL(r.url()).pathname, r.status());
});
page.setDefaultTimeout(7500);
try {
  await page.goto("http://127.0.0.1:5173/sign-in");
  await click("Create an account");
  await fill("name", name);
  await fill("phone", "9876543210");
  await fill("email", email);
  await fill("password", key);
  await fill("confirm", key);
  await page.locator("form .btn").click();
  await click("Book appointment");
  const doctor = page.locator("select").first();
  const assigned = await doctor
    .locator("option")
    .filter({ hasText: "Dr. Ananya Shah" })
    .getAttribute("value");
  if (!assigned) throw Error("Development doctor fixture missing");
  await doctor.selectOption(assigned);
  await page.locator(".slots button").first().click();
  await page.locator("textarea").fill("Synthetic visit");
  await click("Review appointment");
  await click("Confirm booking");
  await expect(page.locator(".visit")).toHaveCount(1);
  await page.reload();
  await expect(page.locator(".visit")).toHaveCount(1);
  console.log("Registration, booking, refresh and persistence OK");
  await signout();
  await login("reception@example.test");
  await click("Appointments");
  await page.locator(".visit").filter({ hasText: name }).click();
  await click("Confirm visit");
  await expect(page.locator(".badge")).toHaveText("Confirmed");
  await signout();
  await login("doctor1@example.test");
  await click("Appointments");
  await page.locator(".visit").filter({ hasText: name }).click();
  await page.locator("textarea").fill("Synthetic record");
  await Promise.all([
    page.waitForResponse((r) => r.url().endsWith("/record")),
    click("Save notes"),
  ]);
  await page.locator("input[type=file]").setInputFiles("public/people.jpg");
  await expect(page.getByText("people.jpg")).toBeVisible();
  await click("Complete visit");
  await expect(page.locator(".badge")).toHaveText("Completed");
  await signout();
  await login(email);
  await click("Medical records");
  await click("Synthetic visit");
  await expect(page.getByText("Synthetic record")).toBeVisible();
  const file = page.waitForEvent("download");
  await click("people.jpg");
  expect((await file).suggestedFilename()).toBe("people.jpg");
  console.log(
    "Reception, doctor confirmation, clinical notes, file upload and patient download OK",
  );
} catch (err) {
  console.error(
    (
      await page
        .locator("body")
        .innerText()
        .catch(() => "")
    ).slice(-360),
  );
  throw err;
} finally {
  await browser.close();
}
