import { chromium } from "@playwright/test";
const b = await chromium.launch({
  channel: "msedge",
  args: ["--disable-gpu", "--disable-extensions"],
  headless: true,
});
try {
  const p = await b.newPage();
  p.on("pageerror", (e) => console.log(e.message));
  await p.goto("http://127.0.0.1:5174/sign-in");
  await p.getByText("Explore demo", { exact: true }).click();
  await p.waitForSelector(".hero", { timeout: 8000 });
  await p.evaluate(() => document.fonts.ready);
  for (const w of [1440, 1280, 1024, 970, 820, 768, 540, 390, 360, 320]) {
    await p.setViewportSize({ width: w, height: 950 });
    if ([1280, 390].includes(w))
      await p.screenshot({ path: "test-results/" + w + ".jpg", quality: 80 });
    console.log(
      w,
      await p.evaluate(() => [
        document.documentElement.scrollWidth,
        document.querySelector(".top").scrollWidth,
        document.querySelector(".upcoming").offsetHeight,
      ]),
    );
  }
  for (const path of [
    "doctors",
    "book",
    "appointments",
    "visit/11",
    "records",
  ]) {
    await p.goto("http://127.0.0.1:5174/" + path);
    await p.waitForSelector("main");
    console.log(
      path,
      await p.evaluate(() => document.documentElement.scrollWidth),
    );
  }
} finally {
  await b.close();
}
