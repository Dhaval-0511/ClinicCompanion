import { chromium, expect } from "@playwright/test";
const b = await chromium.launch({
  channel: "msedge",
  args: ["--disable-gpu", "--disable-extensions"],
});
try {
  const p = await b.newPage();
  p.setDefaultTimeout(10000);
  p.setDefaultNavigationTimeout(45000);
  const errors = [];
  p.on("pageerror", (e) => errors.push(e.message));
  const root = "http://127.0.0.1:5174";
  const click = async (name) =>
    p.getByText(name, { exact: true }).first().click();
  const fill = async (name, value) => p.locator("#" + name).fill(value);
  const submit = async () => p.locator("form .btn").click();
  const email = "test@example.test",
    pass = "MockOnly!92",
    next = "Replacement!83";
  const signout = async () => {
    await p.getByLabel("Account", { exact: true }).click();
    await click("Sign out");
  };
  await p.goto(root + "/admin");
  await expect(p).toHaveURL(root + "/sign-in");
  async function sizes(file) {
    await p.evaluate(() => document.fonts.ready);
    for (const width of [1280, 900, 768, 390, 320]) {
      await p.setViewportSize({ width, height: 830 });
      await p.waitForTimeout(280);
      expect(await p.evaluate(() => document.documentElement.scrollWidth)).toBe(
        width,
      );
      if (width === 1280 || width === 390)
        await p.screenshot({
          path: "test-results/" + file + "-" + width + ".jpg",
          fullPage: true,
        });
    }
  }
  await sizes("signin");
  await click("Create an account");
  await sizes("signup");
  await fill("name", "Test Patient");
  await fill("phone", "9876543210");
  await fill("email", email);
  await fill("password", pass);
  await fill("confirm", "wrong");
  await submit();
  await expect(p.getByRole("alert")).toContainText("match");
  await fill("confirm", pass);
  await submit();
  await expect(p.locator(".hero")).toBeVisible();
  await p.reload();
  await signout();
  await click("Forgot password?");
  await sizes("forgot");
  await fill("email", email);
  await submit();
  await click("Open reset link");
  await sizes("reset");
  const state = await p.evaluate(() => history.state);
  await fill("password", next);
  await fill("confirm", next);
  await submit();
  await expect(p.getByRole("status")).toBeVisible();
  await p.evaluate((state) => {
    history.pushState(state, "", "/reset-password");
    window.dispatchEvent(new PopStateEvent("popstate", { state }));
  }, state);
  await expect(p.getByText("Link unavailable")).toBeVisible();
  await click("Back to sign in");
  await fill("email", email);
  await fill("password", pass);
  await submit();
  await expect(p.getByRole("alert")).toContainText("incorrect");
  await fill("password", next);
  await submit();
  await expect(p.locator(".hero")).toBeVisible();
  await signout();
  await p.goto(root + "/appointments");
  await expect(p).toHaveURL(root + "/sign-in");
  expect(errors).toEqual([]);
  console.log(
    "Account lifecycle, reset replay, guards and 20 viewport checks passed.",
  );
} finally {
  await b.close();
}
