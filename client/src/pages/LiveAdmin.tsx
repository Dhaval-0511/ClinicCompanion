import { useState, useEffect } from "react";
import toast from "react-hot-toast";
import { all, api, mutate } from "../shared/api";
import { roles } from "../shared/clinic";
import { Modal, Empty } from "../shared/ui";
type Row = {
  id: string;
  name?: string;
  action?: string;
  resource?: string;
  time?: string;
  outcome?: string;
  specialty?: string;
  role?: string;
  entity?: string;
  phone?: string;
  specializationId?: string;
  licenseNo?: string;
  fee?: number;
  weekday?: number;
  start?: string;
  finish?: string;
  minutes?: number;
};
const paths = {
  Doctors: "/doctors",
  Patients: "/patients",
  Users: "/users",
  Specialties: "/specializations",
  Deleted: "/admin/deleted",
  Logs: "/admin/logs",
};
type Tab = keyof typeof paths;
export function LiveAdmin() {
  const [tab, set] = useState<Tab>("Doctors"),
    [rows, R] = useState<Row[]>([]),
    [specs, S] = useState<Row[]>([]),
    [q, Q] = useState(""),
    [version, V] = useState(0),
    [edit, E] = useState<Row>(),
    [hours, H] = useState<Row>(),
    [schedule, W] = useState<Row[]>([]),
    [role, P] = useState("Patient"),
    [busy, B] = useState(false);
  const path = paths[tab];
  const lookup = () => V((n) => n + 1);
  useEffect(() => {
    let active = true;
    Promise.all([all<Row>(path), all<Row>(paths.Specialties)])
      .then(([items, types]) => {
        if (active) {
          R(items);
          S(types);
        }
      })
      .catch((e) => toast.error(e.message));
    return () => {
      active = false;
    };
  }, [path, version]);
  useEffect(() => {
    if (!hours) return;
    const prefix = "/doctors/" + hours.id;
    void Promise.all([
      all<Row>(prefix + "/windows"),
      all<Row>(prefix + "/time-off"),
    ])
      .then(([windows, leave]) => W([...windows, ...leave]))
      .catch((e) => toast.error(e.message));
  }, [hours, version]);
  async function save(action: Promise<unknown>) {
    B(true);
    const ok = await mutate(action, "Clinic updated");
    B(false);
    if (ok) {
      lookup();
      E(undefined);
    }
  }
  async function start(row: Row) {
    P(tab === "Doctors" ? "Doctor" : "Patient");
    try {
      E(row.id ? (await api.get<Row>(path + "/" + row.id)).data : row);
    } catch (e) {
      toast.error((e as Error).message);
    }
  }
  const list = rows.filter((r) =>
    Object.values(r).join(" ").toLowerCase().includes(q.toLowerCase()),
  );
  return (
    <>
      <h1>Clinic management</h1>
      <div className="tools">
        {(Object.keys(paths) as Tab[]).map((t) => (
          <button
            key={t}
            className={t === tab ? "btn" : "outline"}
            onClick={() => {
              set(t);
              R([]);
              Q("");
            }}
          >
            {t}
          </button>
        ))}
      </div>
      <section className="panel stack">
        <input
          value={q}
          onChange={(e) => Q(e.target.value)}
          placeholder="Search by name or ID"
        />
        {!["Logs", "Deleted"].includes(tab) && (
          <button className="btn" onClick={() => start({ id: "" })}>
            Add{" "}
            {tab === "Specialties"
              ? "specialty"
              : tab === "Patients"
                ? "walk-in"
                : "account"}
          </button>
        )}
        {list.map((r) => (
          <div className="between" key={r.id}>
            <div className="min-w-0">
              <h3>{r.name || r.action || r.entity}</h3>
              <p>
                {r.role || r.specialty || r.phone || r.resource || r.id}{" "}
                {r.time && new Date(r.time).toLocaleString()} {r.outcome}
              </p>
            </div>
            {tab !== "Logs" && (
              <div className="flex gap-2 flex-wrap">
                {tab === "Doctors" && (
                  <button
                    className="outline"
                    onClick={() => {
                      W([]);
                      H(r);
                    }}
                  >
                    Hours
                  </button>
                )}
                {tab !== "Deleted" && (
                  <button className="outline" onClick={() => start(r)}>
                    Edit
                  </button>
                )}
                <button
                  disabled={busy}
                  className="outline"
                  onClick={() => {
                    if (
                      confirm(
                        (r.entity ? "Restore " : "Archive ") +
                          (r.name || r.entity) +
                          "?",
                      )
                    )
                      void save(
                        r.entity
                          ? api.post("/admin/restore/" + r.entity + "/" + r.id)
                          : api.delete(path + "/" + r.id),
                      );
                  }}
                >
                  {r.entity ? "Restore" : "Archive"}
                </button>
              </div>
            )}
          </div>
        ))}
        {!list.length && <Empty>No matching results</Empty>}
      </section>
      {edit && (
        <Modal
          title={edit.id ? "Edit " + (edit.name ?? "profile") : "New entry"}
          close={() => E(undefined)}
        >
          <form
            className="stack"
            onSubmit={(e) => {
              e.preventDefault();
              const data = Object.fromEntries(new FormData(e.currentTarget));
              const body =
                tab === "Specialties"
                  ? { name: data.fullName }
                  : tab === "Patients"
                    ? {
                        walkInName: data.fullName,
                        walkInPhone: data.phone || null,
                        ...Object.fromEntries(
                          Object.entries(data)
                            .filter(([k]) => !["fullName", "phone"].includes(k))
                            .map(([k, v]) => [k, v || null]),
                        ),
                      }
                    : { ...data, role, fee: Number(data.fee ?? 0) };
              void save(
                edit.id
                  ? api.put(path + "/" + edit.id, body)
                  : api.post(path, body),
              );
            }}
          >
            {(!edit.id || tab !== "Doctors") && (
              <label>
                Name
                <input required name="fullName" defaultValue={edit.name} />
              </label>
            )}
            {tab === "Users" && !edit.id && (
              <label>
                Role
                <select value={role} onChange={(e) => P(e.target.value)}>
                  {roles.map((r) => (
                    <option key={r}>{r}</option>
                  ))}
                </select>
              </label>
            )}
            {tab !== "Specialties" && !(tab === "Doctors" && edit.id) && (
              <label>
                Phone
                <input
                  name="phone"
                  type="tel"
                  required={tab !== "Patients"}
                  defaultValue={edit.phone}
                />
              </label>
            )}
            {!edit.id && ["Users", "Doctors"].includes(tab) && (
              <>
                <label>
                  Email
                  <input name="email" type="email" required />
                </label>
                <label>
                  Temporary password
                  <input
                    type="password"
                    name="password"
                    autoComplete="new-password"
                    required
                    minLength={8}
                  />
                </label>
              </>
            )}
            {tab === "Patients" &&
              Object.entries({
                dateOfBirth: "Birth date",
                gender: "Gender",
                bloodGroup: "Blood group",
                allergies: "Allergies",
                emergencyContactName: "Emergency contact",
                emergencyContactPhone: "Emergency phone",
              }).map(([k, label]) => (
                <label key={k}>
                  {label}
                  <input
                    type={k === "dateOfBirth" ? "date" : "text"}
                    name={k}
                    defaultValue={String(
                      edit[(k === "dateOfBirth" ? "dob" : k) as keyof Row] ??
                        "",
                    )}
                  />
                </label>
              ))}
            {role === "Doctor" && (
              <>
                <label>
                  Specialty
                  <select
                    name="specializationId"
                    defaultValue={edit.specializationId}
                  >
                    {specs.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.name}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  License number
                  <input
                    name="licenseNo"
                    required
                    defaultValue={edit.licenseNo}
                  />
                </label>
                <label>
                  Fee
                  <input
                    type="number"
                    step=".01"
                    name="fee"
                    min="0"
                    defaultValue={edit.fee}
                    required
                  />
                </label>
              </>
            )}
            <button className="btn" disabled={busy}>
              Save
            </button>
          </form>
        </Modal>
      )}
      {hours && (
        <Modal title={hours.name ?? "Schedule"} close={() => H(undefined)}>
          <div className="stack">
            {schedule.map((w) => (
              <div className="between" key={w.id}>
                <p>
                  {w.weekday
                    ? ["", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"][
                        w.weekday
                      ]
                    : "Leave"}{" "}
                  {w.start} – {w.finish} {w.minutes && w.minutes + " min"}
                </p>
                <button
                  className="outline"
                  onClick={() =>
                    save(
                      api.delete(
                        (w.weekday ? "/windows/" : "/time-off/") + w.id,
                      ),
                    )
                  }
                >
                  Remove
                </button>
              </div>
            ))}
            <form
              className="stack"
              onSubmit={(e) => {
                e.preventDefault();
                const d = Object.fromEntries(new FormData(e.currentTarget));
                void save(
                  api.post("/doctors/" + hours.id + "/windows", {
                    isoWeekday: +d.day,
                    opensAt: d.open + ":00",
                    closesAt: d.close + ":00",
                    slotMinutes: +d.slot,
                  }),
                );
              }}
            >
              <label>
                Day
                <select name="day">
                  {[
                    "Monday",
                    "Tuesday",
                    "Wednesday",
                    "Thursday",
                    "Friday",
                    "Saturday",
                    "Sunday",
                  ].map((s, i) => (
                    <option value={i + 1} key={s}>
                      {s}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Start (IST)
                <input name="open" type="time" required />
              </label>
              <label>
                End (IST)
                <input name="close" type="time" required />
              </label>
              <label>
                Minutes
                <input
                  name="slot"
                  type="number"
                  min="1"
                  defaultValue="30"
                  required
                />
              </label>
              <button className="btn" disabled={busy}>
                Add hours
              </button>
            </form>
            <form
              className="stack"
              onSubmit={(e) => {
                e.preventDefault();
                const d = Object.fromEntries(new FormData(e.currentTarget));
                void save(
                  api.post("/doctors/" + hours.id + "/time-off", {
                    startsAt: d.start + ":00+05:30",
                    endsAt: d.end + ":00+05:30",
                  }),
                );
              }}
            >
              <label>
                Leave starts (IST)
                <input type="datetime-local" name="start" required />
              </label>
              <label>
                Leave ends (IST)
                <input type="datetime-local" name="end" required />
              </label>
              <button className="outline" disabled={busy}>
                Add leave
              </button>
            </form>
          </div>
        </Modal>
      )}
    </>
  );
}
