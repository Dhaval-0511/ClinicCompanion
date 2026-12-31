import ReactDOM from "react-dom/client";
import { useState } from "react";
import {
  BrowserRouter,
  NavLink,
  Link,
  Routes,
  Route,
  Navigate,
  useNavigate,
  useLocation,
} from "react-router-dom";
import {
  LayoutGrid,
  Stethoscope,
  CalendarDays,
  FolderHeart,
  Bell,
  ChevronDown,
  LogOut,
  Settings2,
  Check,
  Sun,
  Moon,
} from "lucide-react";
import { Toaster } from "react-hot-toast";
import "@fontsource-variable/inter";
import "./style.css";
import { useClinic, useVisits, active, type User } from "./shared/clinic";
import { Avatar, Modal, VisitRow, Empty } from "./shared/ui";
import { Overview, Appointments, Doctors, Records } from "./pages/Dashboard";
import { Booking, Details } from "./pages/Visits";
import { LiveAdmin } from "./pages/LiveAdmin";
import { Admin } from "./pages/Accounts";
import { Auth } from "./pages/Auth";
import { Home } from "./pages/Home";
import { remember, localPatients, currentId } from "./features/auth/local";
import { demo, boot, logout } from "./shared/api";
if (demo) {
  const profiles = [...useClinic.getState().users, ...localPatients()];
  useClinic.setState({
    users: profiles,
    user: profiles.find((u) => u.id === currentId()) ?? null,
  });
}
function Brand() {
  return (
    <Link className="brand" to="/">
      <svg viewBox="0 0 40 40" width="39" fill="currentColor" aria-hidden>
        {[0, 90, 180, 270].map((a) => (
          <path
            key={a}
            transform={"rotate(" + a + " 20 20)"}
            d="M13 1h7a7 7 0 017 7v5l-7 7-7-7Z"
            opacity={a === 90 || a === 270 ? 0.72 : 1}
          />
        ))}
      </svg>
      CARS
    </Link>
  );
}
function App() {
  const { user, users, switchUser } = useClinic();
  const [panel, set] = useState(""),
    [dark, theme] = useState(false),
    [seen, read] = useState(false);
  const navigate = useNavigate(),
    loc = useLocation();
  const upcoming = useVisits().filter(active);
  const close = () => set("");
  function select(u: User | null) {
    if (demo) remember(u?.id as number | undefined);
    else if (!u) void logout();
    switchUser(u);
    close();
    read(false);
    const query = new URLSearchParams(loc.search);
    const doctor = useClinic
      .getState()
      .doctors.find((d) => !d.deleted && String(d.id) === query.get("doctor"));
    const booking = u?.role === "Patient" && query.get("book") === "1";
    navigate(
      !u
        ? "/sign-in"
        : booking
          ? "/book" + (doctor ? "?doctor=" + encodeURIComponent(doctor.id) : "")
          : "/",
      { replace: true },
    );
  }
  if (!user)
    return (
      <Routes>
        <Route
          path="/"
          element={
            <Home brand={<Brand />} dark={dark} toggle={() => theme(!dark)} />
          }
        />
        <Route path="/doctors" element={<Navigate replace to="/#doctors" />} />
        {["/sign-in", "/sign-up", "/forgot-password", "/reset-password"].map(
          (path) => (
            <Route
              path={path}
              key={path}
              element={<Auth key={path} select={select} brand={<Brand />} />}
            />
          ),
        )}
        <Route path="*" element={<Navigate replace to="/sign-in" />} />
      </Routes>
    );
  const patient = user.role === "Patient",
    admin = user.role === "Admin",
    doctor = user.role === "Doctor";
  const links = [
    { to: "/", label: "Overview", icon: LayoutGrid },
    { to: "/appointments", label: "Appointments", icon: CalendarDays },
    ...(!doctor
      ? [{ to: "/doctors", label: "Find doctors", icon: Stethoscope }]
      : []),
    ...(user.role !== "Receptionist"
      ? [{ to: "/records", label: "Medical records", icon: FolderHeart }]
      : []),
    ...(admin ? [{ to: "/admin", label: "Manage", icon: Settings2 }] : []),
  ];
  return (
    <div className={dark ? "dark app" : "app"}>
      <header className="top">
        <div className="wrap between">
          <Brand />
          <nav>
            {links.map((l) => (
              <NavLink key={l.to} to={l.to}>
                <l.icon />
                {l.label}
              </NavLink>
            ))}
          </nav>
          <div className="flex items-center">
            <button
              aria-label="Notifications"
              className="bell icon"
              onClick={() => {
                set("Notifications");
                read(true);
              }}
            >
              <Bell />
              {!seen && upcoming.length > 0 && <i />}
            </button>
            <button
              className="profile"
              aria-label={user.email ? "Account" : "Account and demo roles"}
              onClick={() => set("Account")}
            >
              <Avatar id={user.id} name={user.name} />
              <span>
                {user.name}
                <small>{user.role}</small>
              </span>
              <ChevronDown size={16} />
            </button>
          </div>
        </div>
      </header>
      <main key={user.id + loc.pathname + loc.search} className="wrap">
        <Routes>
          <Route path="/" element={<Overview />} />
          <Route path="/appointments" element={<Appointments />} />
          <Route path="/visit/:id" element={<Details />} />
          {!doctor && (
            <>
              <Route path="/doctors" element={<Doctors />} />
              <Route path="/book" element={<Booking />} />
            </>
          )}
          {(admin || patient || doctor) && (
            <Route path="/records" element={<Records />} />
          )}
          {admin && (
            <Route path="/admin" element={demo ? <Admin /> : <LiveAdmin />} />
          )}
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </main>
      {panel && (
        <Modal title={panel} close={close}>
          {panel === "Notifications" ? (
            <div onClick={close}>
              {upcoming.map((v) => (
                <VisitRow key={v.id} v={v} />
              ))}
              {!upcoming.length && <Empty>No upcoming appointments</Empty>}
            </div>
          ) : (
            <div className="stack">
              <button className="outline" onClick={() => theme(!dark)}>
                {dark ? <Sun /> : <Moon />}Switch to {dark ? "light" : "dark"}{" "}
                mode
              </button>
              {!user.email && (
                <>
                  <p>Demo accounts · Clinic changes reset on reload</p>
                  {users
                    .filter((u) => !u.deleted && !u.email)
                    .map((u) => (
                      <button
                        key={u.id}
                        className="flex gap-3 items-center text-left"
                        onClick={() => select(u)}
                      >
                        <Avatar id={u.id} name={u.name} />
                        <span className="flex-1">
                          {u.name}
                          <small>{u.role}</small>
                        </span>
                        {u.id === user.id && <Check />}
                      </button>
                    ))}
                </>
              )}
              <button className="outline" onClick={() => select(null)}>
                <LogOut />
                Sign out
              </button>
            </div>
          )}
        </Modal>
      )}
    </div>
  );
}
async function start() {
  if (!demo) await boot();
  ReactDOM.createRoot(document.getElementById("root")!).render(
    <BrowserRouter>
      <App />
      <Toaster />
    </BrowserRouter>,
  );
}
void start();
