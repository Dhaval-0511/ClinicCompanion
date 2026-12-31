import { useState } from "react";
import { Link } from "react-router-dom";
import {
  format,
  startOfMonth,
  addMonths,
  getDaysInMonth,
  addDays,
} from "date-fns";
import {
  CalendarDays,
  ArrowRight,
  ChevronLeft,
  ChevronRight,
  FileText,
  Download,
  Search,
} from "lucide-react";
import {
  today,
  date,
  day,
  useVisits,
  useClinic,
  active,
  download,
  clinical,
} from "../shared/clinic";
import { Book, VisitRow, Empty, Avatar } from "../shared/ui";
function Calendar() {
  const [month, move] = useState(startOfMonth(today()));
  const visits = useVisits().filter((v) => v.status !== "Cancelled");
  return (
    <section className="panel calendar">
      <header className="between">
        <h2>{format(month, "MMMM yyyy")}</h2>
        <div className="flex gap-2">
          {[-1, 1].map((n) => (
            <button
              key={n}
              className="icon"
              aria-label={n === 1 ? "Next month" : "Previous month"}
              onClick={() => move(addMonths(month, n))}
            >
              {n === 1 ? <ChevronRight /> : <ChevronLeft />}
            </button>
          ))}
        </div>
      </header>
      <div className="days">
        {["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"].map((d) => (
          <small key={d}>{d}</small>
        ))}
        {Array.from(
          {
            length: Math.ceil((month.getDay() + getDaysInMonth(month)) / 7) * 7,
          },
          (_, i) => {
            const d = addDays(month, i - month.getDay()),
              s = day(d),
              marked = visits.some((v) => v.start.startsWith(s));
            return (
              <Link
                key={s}
                aria-label={
                  format(d, "MMMM d, yyyy") + (marked ? ", appointment" : "")
                }
                to={"/appointments?day=" + s}
                className={
                  (s === date(0)
                    ? "current"
                    : month.getMonth() !== d.getMonth()
                      ? "faint"
                      : "") + (marked ? " marked" : "")
                }
              >
                {d.getDate()}
              </Link>
            );
          },
        )}
      </div>
    </section>
  );
}
function Title({ children, to }: { children: string; to: string }) {
  return (
    <header className="between">
      <h2>{children}</h2>
      <Link className="textlink" to={to}>
        View all <ArrowRight size={16} />
      </Link>
    </header>
  );
}
export function Overview() {
  const user = useClinic((s) => s.user!),
    visits = useVisits().filter(active),
    now = today(),
    h = now.getHours();
  return (
    <>
      <section className="hero">
        <div className="stamp">
          <CalendarDays size={17} />
          {format(now, "EEEE, MMMM d, yyyy")}
        </div>
        <h1>
          Good {h < 12 ? "morning" : h < 17 ? "afternoon" : "evening"},{" "}
          {user.name.split(" ")[0] === "Dr."
            ? user.name.split(" ").slice(0, 2).join(" ")
            : user.name.split(" ")[0]}
          !
        </h1>
        <p>
          {user.role === "Patient"
            ? "Here's your health overview for today."
            : "Here's your clinic schedule for today."}
        </p>
        {user.role === "Doctor" ? (
          <Link className="btn" to="/appointments">
            View schedule <ArrowRight />
          </Link>
        ) : (
          <Book />
        )}
      </section>
      <div className="dashboard">
        <section className="panel upcoming">
          <Title to="/appointments">Upcoming appointments</Title>
          {visits.slice(0, 2).map((v) => (
            <VisitRow v={v} key={v.id} />
          ))}
          {!visits.length && <Empty>No upcoming appointments</Empty>}
        </section>
        <Calendar />
      </div>
      {user.role !== "Receptionist" && <Records compact />}
    </>
  );
}
export function Appointments() {
  const [filter, set] = useState("Upcoming"),
    [q, search] = useState(""),
    [selected, pick] = useState(
      new URLSearchParams(location.search).get("day") || "",
    );
  const { user, users, doctors } = useClinic(),
    visits = useVisits().filter(
      (v) =>
        (selected
          ? v.start.startsWith(selected)
          : filter === "All" ||
            (filter === "Upcoming" ? active(v) : !active(v))) &&
        [
          doctors.find((d) => d.id === v.doctor)?.name,
          users.find((u) => u.id === v.patient)?.name,
          v.status,
        ]
          .join(" ")
          .toLowerCase()
          .includes(q.toLowerCase()),
    );
  return (
    <>
      <header className="between">
        <h1>Appointments</h1>
        {user?.role !== "Doctor" && <Book to={"/book?day=" + selected} />}
      </header>
      <div className="tools">
        <input
          placeholder="Search by name or status"
          aria-label="Search appointments"
          value={q}
          onChange={(e) => search(e.target.value)}
        />
        <input
          type="date"
          aria-label="Filter by date"
          value={selected}
          onChange={(e) => pick(e.target.value)}
        />
        {["Upcoming", "History", "All"].map((f) => (
          <button
            key={f}
            className={!selected && filter === f ? "btn" : "outline"}
            onClick={() => {
              pick("");
              set(f);
            }}
          >
            {f}
          </button>
        ))}
      </div>
      <section className="panel">
        {(filter === "History" && !selected ? visits.reverse() : visits).map(
          (v) => (
            <VisitRow v={v} key={v.id} />
          ),
        )}
        {!visits.length && (
          <Empty>
            No appointments found{selected ? " for this date" : ""}.
          </Empty>
        )}
      </section>
    </>
  );
}
export function Doctors() {
  const { doctors, specialties } = useClinic(),
    [q, set] = useState(""),
    [spec, select] = useState("");
  const list = doctors.filter(
    (d) =>
      !d.deleted &&
      (!spec || d.specialty === spec) &&
      d.name.toLowerCase().includes(q.toLowerCase()),
  );
  return (
    <>
      <h1>Find doctors</h1>
      <div className="tools">
        <Search />
        <input
          placeholder="Search doctors"
          aria-label="Search doctors"
          onChange={(e) => set(e.target.value)}
        />
        <select aria-label="Specialty" onChange={(e) => select(e.target.value)}>
          <option value="">All specialties</option>
          {specialties.map((s) => (
            <option key={s}>{s}</option>
          ))}
        </select>
      </div>
      <div className="cards">
        {list.map((d) => (
          <section key={d.id} className="panel stack">
            <Avatar {...d} />
            <h2>{d.name}</h2>
            <p>
              {d.specialty} · ₹{d.fee}
            </p>
            <p>Select a date to see available times.</p>
            <Book to={"/book?doctor=" + d.id} />
          </section>
        ))}
      </div>
      {!list.length && <Empty>No doctors match these filters.</Empty>}
    </>
  );
}
export function Records({ compact = false }: { compact?: boolean }) {
  const { user, doctors, users } = useClinic();
  const list = useVisits()
    .filter(
      (v) =>
        clinical(user!, v) &&
        (v.files.length ||
          ((v.notes || v.diagnosis) && user?.role !== "Admin")),
    )
    .reverse();
  return (
    <section className="panel records">
      {compact ? (
        <Title to="/records">Recent medical records</Title>
      ) : (
        <h1>Medical records</h1>
      )}
      {list.slice(0, compact ? 3 : undefined).map((v) => (
        <div key={v.id} className="record">
          <span className="file">
            <FileText />
          </span>
          <Link className="flex-1" to={"/visit/" + v.id}>
            <h3>
              {user?.role === "Patient"
                ? v.reason || "Consultation"
                : users.find((u) => u.id === v.patient)?.name}
            </h3>
            <p>
              {doctors.find((d) => d.id === v.doctor)?.name} ·{" "}
              {format(new Date(v.start), "MMM d, yyyy")}
            </p>
          </Link>
          {v.files.length > 0 && (
            <button
              className="icon"
              aria-label="Download latest file"
              onClick={() => download(v.files.at(-1)!)}
            >
              <Download />
            </button>
          )}
        </div>
      ))}
      {!list.length && <Empty>Your records will appear here.</Empty>}
    </section>
  );
}
