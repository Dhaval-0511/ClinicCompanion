import { chromium, expect } from "@playwright/test";
const b = await chromium.launch({
  channel: "msedge",
  args: ["--disable-gpu", "--disable-extensions"],
});
const p = await b.newPage({ baseURL: "http://127.0.0.1:5173" });
p.setDefaultTimeout(15000);
const errors = [];
p.on("pageerror", (e) => errors.push(e.message));
async function widths(label) {
  await p.evaluate(() => document.fonts.ready);
  for (const width of [
    320, 360, 390, 430, 540, 768, 820, 960, 970, 1024, 1121, 1280, 1440, 1920,
  ]) {
    await p.setViewportSize({ width, height: width === 820 ? 390 : 844 });
    const issues = await p.evaluate(() =>
      [
        ...document.querySelectorAll(
          "body,header,main,nav,.panel,.visit,.when,.record,.slots,.days,dialog[open],form,.tools,.between,.public-bar,.specialty-list,.cards",
        ),
      ]
        .filter((el) => el.scrollWidth > el.clientWidth + 2)
        .map((el) => el.className || el.tagName),
    );
    if (issues.length) errors.push([label, width, issues]);
    if (label === "home" && [320, 390, 820, 1280].includes(width))
      await p.screenshot({
        path: "test-results/home-" + width + ".jpg",
        quality: 78,
      });
  }
  console.log(label, errors.length);
  await p.setViewportSize({ width: 360, height: 760 });
}
try {
  await p.goto("/");
  await p.waitForSelector(".specialty-list a");
  await widths("home");
  await p.getByLabel("Menu", { exact: true }).click();
  await p.locator('[href="#specialties"]').click();
  await p.locator(".specialty-list a").first().click();
  const specialty = await p.locator("#doctors select").inputValue();
  expect(specialty).toBeTruthy();
  for (const s of await p.locator("#doctors article p").allTextContents())
    expect(s).toBe(specialty);
  await p.locator("input[type=search]").fill("zzzzzzzz");
  await p.getByText("Clear filters").click();
  await p.getByText("Privacy", { exact: true }).click();
  await p.getByRole("button", { name: "Close" }).click();
  await p.getByLabel("Dark mode").click();
  await p.locator("summary").first().click();
  await expect(p.locator("details p").first()).toBeVisible();
  await p.locator("#doctors article a").last().click();
  const id = new URL(p.url()).searchParams.get("doctor");
  expect(id).toBeTruthy();
  await widths("login");
  await p.getByText("Create an account").click();
  await widths("register");
  await p.locator('a[href^="/sign-in"]').first().click();
  expect(new URL(p.url()).searchParams.get("doctor")).toBe(id);
  const login = p.url();
  for (const path of ["forgot-password", "reset-password"]) {
    await p.goto("/" + path);
    await p.waitForSelector(".auth-form");
    await widths(path);
  }
  await p.goto(login);
  await p.fill("#email", "patient1@example.test");
  await p.fill("#password", process.env.Seed__Password);
  await p.locator("form .btn").click();
  await p.waitForURL("**/book?doctor=*");
  await expect(p.locator("main select").first()).toHaveValue(id);
  await widths("booking");
  for (const path of ["/", "/doctors", "/appointments", "/records"]) {
    await p.locator('nav a[href="' + path + '"]').click();
    await p.waitForURL("http://127.0.0.1:5173" + path);
    await widths(path);
    if (path === "/appointments" && (await p.locator(".visit").count())) {
      await p.locator(".visit").first().click();
      await p.waitForURL("**/visit/*");
      await widths("details");
    }
  }
  await p.getByLabel("Account", { exact: true }).click();
  await widths("account");
} finally {
  console.log(JSON.stringify(errors));
  await b.close();
}
expect(errors).toEqual([]);
