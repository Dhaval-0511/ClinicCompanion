import { it, expect, vi, afterEach } from "vitest";
import {
  available,
  canCancel,
  checkFile,
  permitted,
  useClinic,
  clinical,
  date,
} from "../src/shared/clinic";
const { users, visits } = useClinic.getState();
const v = visits[0];
afterEach(() => {
  vi.useRealTimers();
});
it("rejects double booking and frees a cancelled slot", () => {
  expect(available(visits, 1, v.start)).toBe(false);
  expect(available([{ ...v, status: "Cancelled" }], 1, v.start)).toBe(true);
  expect(available([], 1, date(1) + "T09:15")).toBe(false);
  expect(available([], 1, date(-1) + "T09:00")).toBe(false);
});
it("enforces the cancellation cutoff in clinic time", () => {
  vi.useFakeTimers();
  vi.setSystemTime(new Date("2026-05-01T10:00:00+05:30"));
  expect(canCancel({ ...v, start: "2026-05-01T12:00" })).toBe(true);
  expect(canCancel({ ...v, start: "2026-05-01T11:59" })).toBe(false);
});
it("limits appointment and clinical views by role", () => {
  expect(permitted(users[0], v)).toBe(true);
  expect(permitted(users[1], v)).toBe(true);
  expect(permitted(users[2], v)).toBe(false);
  expect(permitted(users[6], v)).toBe(false);
  expect(clinical(users[4], v)).toBe(false);
});
it("checks the file type and size boundary", () => {
  const file = (size: number) =>
    new File([new Uint8Array(size)], "test.pdf", { type: "application/pdf" });
  expect(checkFile(file(5242880))).toBe(true);
  expect(checkFile(file(5242881))).toBe(false);
  expect(checkFile(new File([""], "x.exe", { type: "image/png" }))).toBe(false);
});
