import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import {
  ArrowLeft,
  ArrowRight,
  Eye,
  EyeOff,
  Mail,
  LockKeyhole,
  UserRound,
  Phone,
  MailCheck,
  KeyRound,
  CheckCircle2,
} from "lucide-react";
import { useClinic, type User } from "../shared/clinic";
import {
  emailSchema,
  passwordHint,
  passwordSchema,
  profileSchema,
  register,
  login,
  requestReset,
  validReset,
  reset,
} from "../features/auth/local";
import { api, sign, demo } from "../shared/api";
import "./auth.css";
const titles = {
  "/sign-in": ["Welcome back", "Sign in to your clinic account."],
  "/sign-up": [
    "Create your account",
    "Register as a patient to book your first visit.",
  ],
  "/forgot-password": [
    "Forgot password?",
    "Enter the email you used to create your account.",
  ],
  "/reset-password": [
    "Set a new password",
    "Choose a new password for your account.",
  ],
};
export function Auth({
  select,
  brand,
}: {
  select: (user: User) => void;
  brand: React.ReactNode;
}) {
  const { pathname, state, search } = useLocation(),
    navigate = useNavigate();
  const path = pathname as keyof typeof titles;
  const [heading, sub] = titles[path];
  const signup = path === "/sign-up",
    forgot = path === "/forgot-password",
    changing = path === "/reset-password",
    signin = path === "/sign-in";
  const [busy, setBusy] = useState(false),
    [error, report] = useState(""),
    [inbox, show] = useState<string | null>(null);
  const params = new URLSearchParams(location.hash.slice(1));
  const token = demo ? (state?.token ?? "") : (params.get("token") ?? ""),
    expired =
      changing && (demo ? !validReset(token) : !token || !params.get("id"));
  const { users } = useClinic();
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (busy) return;
    const data = Object.fromEntries(new FormData(e.currentTarget));
    report("");
    const email = emailSchema.safeParse(data.email);
    if (!changing && !email.success)
      return report("Enter a valid email address.");
    const password = String(data.password ?? "");
    if (signup || changing) {
      if (!passwordSchema.safeParse(password).success)
        return report(passwordHint);
      if (password !== data.confirm)
        return report("The two passwords do not match.");
    }
    setBusy(true);
    try {
      if (!demo) {
        if (forgot) {
          await api.post("/auth/forgot-password", { email: email.data });
          show("");
          return;
        }
        if (changing) {
          await api.post("/auth/reset-password", {
            userId: params.get("id"),
            token,
            password,
          });
          navigate("/sign-in", { replace: true, state: { updated: true } });
          return;
        }
        if (signup) {
          const p = profileSchema.safeParse(data);
          if (!p.success) return report(p.error.issues[0].message);
          select(
            await sign("register", {
              fullName: p.data.name,
              phone: p.data.phone,
              email: p.data.email,
              password,
            }),
          );
          return;
        }
        select(await sign("login", { email: email.data, password }));
        return;
      }
      if (forgot) {
        show(requestReset(email.data!) ?? "");
        return;
      }
      if (changing) {
        await reset(token, password);
        navigate("/sign-in", { replace: true, state: { updated: true } });
        return;
      }
      if (signup) {
        const profile = profileSchema.safeParse(data);
        if (!profile.success) return report(profile.error.issues[0].message);
        const patient = await register(profile.data, password);
        useClinic.setState({ users: [...users, patient] });
        select(patient);
        return;
      }
      const account = await login(email.data!, password);
      const patient = users.find((u) => u.id === account.id && !u.deleted);
      if (!patient) throw Error("This account is unavailable.");
      select(patient);
    } catch (err) {
      report(
        err instanceof Error ? err.message : "Unable to continue. Try again.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="app access">
      <aside>
        {brand}
        <div>
          <h2>
            Your care,
            <br />
            all in one place.
          </h2>
          <p>
            Book appointments, check your schedule and access your medical
            records.
          </p>
        </div>
      </aside>
      <main>
        <div className="auth-form">
          {forgot || changing ? (
            <Link className="textlink back" to="/sign-in">
              <ArrowLeft />
              Back to sign in
            </Link>
          ) : null}
          {inbox !== null ? (
            <>
              <MailCheck className="auth-symbol" />
              {!demo ? (
                <>
                  <h1>Check your inbox</h1>
                  <p>
                    If the account exists, a password reset link will be sent.
                    It expires in 15 minutes.
                  </p>
                </>
              ) : (
                <>
                  <h1>Check your demo inbox</h1>
                  <p>
                    If this email belongs to a patient registered in this tab, a
                    reset link is available below.
                  </p>
                  <section className="mailbox">
                    <strong>Local inbox</strong>
                    <p>
                      No email is sent. Only the latest link works, for 15
                      minutes or until you reload the page.
                    </p>
                    {inbox ? (
                      <Link
                        className="btn"
                        to="/reset-password"
                        state={{ token: inbox }}
                      >
                        Open reset link <ArrowRight />
                      </Link>
                    ) : (
                      <p>No messages in this demo inbox.</p>
                    )}
                  </section>
                </>
              )}
              <button className="textlink" onClick={() => show(null)}>
                Try another email
              </button>
            </>
          ) : expired ? (
            <>
              <KeyRound className="auth-symbol" />
              <h1>Link unavailable</h1>
              <p>This reset link is invalid, expired or already used.</p>
              <Link className="btn" to="/forgot-password">
                Request another link
              </Link>
            </>
          ) : (
            <>
              <h1>{heading}</h1>
              <p>{sub}</p>
              {signin && state?.updated && (
                <div className="updated" role="status">
                  <CheckCircle2 size={18} />
                  Password updated. Sign in with your new password.
                </div>
              )}
              <form onSubmit={submit}>
                {signup && (
                  <div className="identity">
                    <Field name="name" label="Full name" auto="name" />
                    <Field
                      name="phone"
                      label="Phone number"
                      auto="tel"
                      type="tel"
                    />
                  </div>
                )}
                {!changing && (
                  <Field
                    name="email"
                    label="Email address"
                    auto="email"
                    type="email"
                  />
                )}
                {!forgot && (
                  <Field
                    name="password"
                    label={changing ? "New password" : "Password"}
                    type="password"
                    auto={signin ? "current-password" : "new-password"}
                    forgot={signin}
                  />
                )}
                {(signup || changing) && (
                  <>
                    <small>{passwordHint}</small>
                    <Field
                      name="confirm"
                      label="Confirm password"
                      type="password"
                      auto="new-password"
                    />
                  </>
                )}
                {error && <p role="alert">{error}</p>}
                <button className="btn" disabled={busy}>
                  {busy
                    ? "Please wait…"
                    : signin
                      ? "Sign in"
                      : signup
                        ? "Create account"
                        : forgot
                          ? "Send reset link"
                          : "Reset password"}
                  <ArrowRight />
                </button>
              </form>
              {(signin || signup) && (
                <p className="auth-switch">
                  {signin ? "New to CARS?" : "Already have an account?"}{" "}
                  <Link to={(signin ? "/sign-up" : "/sign-in") + search}>
                    {signin ? "Create an account" : "Sign in"}
                  </Link>
                </p>
              )}
              {demo && signin && (
                <>
                  <div className="divider">or</div>
                  <button
                    className="outline"
                    disabled={busy}
                    onClick={() =>
                      select(
                        users.find((u) => u.id === 4 && !u.deleted) ??
                          users.find((u) => Number(u.id) <= 10 && !u.deleted)!,
                      )
                    }
                  >
                    Explore demo
                  </button>
                </>
              )}
            </>
          )}
          {demo && (
            <small className="notice">
              Local demo · Use fictional details and a test password. Accounts
              last only in this tab.
            </small>
          )}
        </div>
      </main>
    </div>
  );
}
function Field({
  name,
  label,
  auto,
  type = "text",
  forgot,
}: {
  name: string;
  label: string;
  auto: string;
  type?: string;
  forgot?: boolean;
}) {
  const [visible, set] = useState(false);
  const Icon =
    type === "password"
      ? LockKeyhole
      : type === "email"
        ? Mail
        : type === "tel"
          ? Phone
          : UserRound;
  return (
    <div>
      <div className="between">
        <label htmlFor={name}>{label}</label>
        {forgot && <Link to="/forgot-password">Forgot password?</Link>}
      </div>
      <div className="entry">
        <Icon />
        <input
          required
          id={name}
          name={name}
          type={visible ? "text" : type}
          autoComplete={auto}
          maxLength={type === "password" ? 128 : type === "email" ? 254 : 80}
          placeholder={
            type === "email"
              ? "name@example.com"
              : type === "tel"
                ? "Mobile number"
                : name === "name"
                  ? "Your full name"
                  : name === "confirm"
                    ? "Repeat your password"
                    : "Enter your password"
          }
        />
        {type === "password" && (
          <button
            type="button"
            aria-label={(visible ? "Hide " : "Show ") + label.toLowerCase()}
            onClick={() => set(!visible)}
          >
            {visible ? <EyeOff /> : <Eye />}
          </button>
        )}
      </div>
    </div>
  );
}
