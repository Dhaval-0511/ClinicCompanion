import { z } from "zod";
import type { User } from "../../shared/clinic";

export const emailSchema = z
  .string()
  .trim()
  .toLowerCase()
  .pipe(z.email("Enter a valid email address."));
export const passwordHint =
  "Use at least 8 characters, including uppercase, lowercase, a number and a symbol.";
export const passwordSchema = z
  .string()
  .min(8, passwordHint)
  .max(128)
  .regex(
    /^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^\w\s]|.*_).+$/,
    passwordHint,
  );
export const profileSchema = z.object({
  name: z.string().trim().min(2, "Enter your full name.").max(80),
  phone: z
    .string()
    .trim()
    .regex(
      /^(?:[6-9]\d{9}|\+[1-9]\d{7,14})$/,
      "Use a 10-digit Indian mobile number or include your country code with +.",
    ),
  email: emailSchema,
});

type Profile = z.infer<typeof profileSchema>;
type Account = {
  profile: Profile;
  id: number;
  salt: string;
  verifier: string;
  failures: number;
  until: number;
};
const key = "cars.demo.accounts.v1";
const session = "cars.demo.active";
function read(): Account[] {
  return JSON.parse(sessionStorage.getItem(key) ?? "[]");
}
function write(list: Account[]) {
  sessionStorage.setItem(key, JSON.stringify(list));
}
function asUser({ profile, id }: Account): User {
  return { id, name: profile.name, email: profile.email, role: "Patient" };
}
export const localPatients = () => read().map(asUser);
export const currentId = () => Number(sessionStorage.getItem(session));
export function remember(id?: number) {
  if (id) sessionStorage.setItem(session, String(id));
  else sessionStorage.removeItem(session);
}
async function derive(password: string, salt: string) {
  const encoder = new TextEncoder();
  const key = await crypto.subtle.importKey(
    "raw",
    encoder.encode(password),
    "PBKDF2",
    false,
    ["deriveBits"],
  );
  const bytes = await crypto.subtle.deriveBits(
    {
      name: "PBKDF2",
      salt: encoder.encode(salt),
      iterations: 600000,
      hash: "SHA-256",
    },
    key,
    256,
  );
  return btoa(String.fromCharCode(...new Uint8Array(bytes)));
}
const unavailable = "Email or password is incorrect.";
export async function register(profile: Profile, password: string) {
  const salt = crypto.randomUUID(),
    verifier = await derive(password, salt);
  const accounts = read();
  if (accounts.some((a) => a.profile.email === profile.email))
    throw Error(
      "That email is already registered in this tab. Sign in or reset your password.",
    );
  const account = {
    id: Date.now(),
    profile,
    salt,
    verifier,
    failures: 0,
    until: 0,
  };
  write([...accounts, account]);
  return asUser(account);
}
export async function login(email: string, password: string) {
  const accounts = read(),
    account = accounts.find((a) => a.profile.email === email);
  if (!account) throw Error(unavailable);
  const now = Date.now();
  if (account.until > now)
    throw Error("Too many attempts. Wait five minutes or reset your password.");
  if (account.until) {
    account.failures = 0;
    account.until = 0;
  }
  if ((await derive(password, account.salt)) !== account.verifier) {
    if (++account.failures >= 5) account.until = Date.now() + 300000;
    write(accounts);
    throw Error(
      account.until
        ? "Too many attempts. Wait five minutes or reset your password."
        : unavailable,
    );
  }
  account.failures = 0;
  write(accounts);
  return asUser(account);
}
// A simulated mailbox for this tab only. No real email or server-side identity checks.
let pending: { email: string; token: string; expires: number } | undefined;
export function requestReset(email: string) {
  pending = read().some((a) => a.profile.email === email)
    ? { email, token: crypto.randomUUID(), expires: Date.now() + 900000 }
    : undefined;
  return pending?.token;
}
export function validReset(token: string) {
  return !!pending && pending.token === token && Date.now() < pending.expires;
}
export async function reset(token: string, password: string) {
  const salt = crypto.randomUUID(),
    verifier = await derive(password, salt);
  const accounts = read(),
    account = accounts.find((a) => a.profile.email === pending?.email);
  if (!validReset(token) || !account)
    throw Error("This link has expired. Request another link.");
  Object.assign(account, { salt, verifier, until: 0, failures: 0 });
  write(accounts);
  pending = undefined;
  remember();
}
