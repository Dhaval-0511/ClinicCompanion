import { api, mutate, demo, localStamp } from "../shared/api";
import { useState, useEffect } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { format } from "date-fns";
import { ArrowLeft, Download, Upload } from "lucide-react";
import toast from "react-hot-toast";
import {
  useClinic,
  useVisits,
  active,
  date,
  checkFile,
  canCancel,
  available,
  times,
  displayTime,
  download,
  type Visit,
} from "../shared/clinic";
import { Avatar, Modal } from "../shared/ui";
export function Booking() {
  const { user, users, doctors, visits, save } = useClinic();
  const params = new URLSearchParams(location.search),
    old = useVisits().find(
      (v) => v.id === (demo ? Number(params.get("edit")) : params.get("edit")),
    );
  const options = doctors.filter((d) => !d.deleted),
    people = users.filter((u) => !u.deleted && u.role === "Patient");
  const [doc, D] = useState(
      old?.doctor ||
        (demo ? Number(params.get("doctor")) : params.get("doctor")) ||
        options[0]?.id,
    ),
    [patient, P] = useState(
      old?.patient || (user?.role === "Patient" ? user.id : people[0]?.id),
    ),
    [day, S] = useState(
      (params.get("day") || "") >= date(0) ? params.get("day")! : date(1),
    ),
    [time, T] = useState(""),
    [reason, R] = useState(old?.reason || ""),
    [review, set] = useState(false);
  const navigate = useNavigate(),
    doctor = options.find((d) => d.id === doc),
    start = day + "T" + time;
  const [slots, changeSlots] = useState<string[]>([]),
    [retry, reload] = useState(0),
    [busy, setBusy] = useState(false);
  useEffect(() => {
    if (demo || !doc || !day) return;
    let valid = true;
    changeSlots([]);
    api
      .get<{ startTime: string }[]>("/doctors/" + doc + "/slots", {
        params: { date: day },
      })
      .then(({ data }) => {
        if (valid)
          changeSlots(data.map((s) => localStamp(s.startTime).slice(11)));
      })
      .catch((e) => {
        if (valid) toast.error(e.message);
      });
    return () => {
      valid = false;
    };
  }, [doc, day, retry]);
  if (params.has("edit") && (!old || !active(old) || user?.role === "Admin"))
    return <p>Rescheduling unavailable</p>;
  if (!doctor || !people.length) return <p>No available doctors or patients</p>;
  async function book() {
    if (!demo) {
      setBusy(true);
      const startTime = start + ":00+05:30";
      const saved = await mutate(
        old
          ? api.put("/appointments/" + old.id + "/reschedule", {
              startTime,
              version: old.version,
            })
          : api.post("/appointments", {
              doctorId: doc,
              patientId: user?.role === "Patient" ? undefined : patient,
              startTime,
              reason,
            }),
        old ? "Appointment rescheduled" : "Appointment requested",
      );
      setBusy(false);
      if (saved) navigate("/appointments");
      else {
        set(false);
        T("");
        reload((n) => n + 1);
      }
      return;
    }
    if (!available(visits, doc, start)) {
      set(false);
      T("");
      toast.error("Slot unavailable. Choose another time.");
      return;
    }
    const v: Visit = old
      ? { ...old, start, reason }
      : {
          patient,
          doctor: doc,
          start,
          reason,
          id: Date.now(),
          status: "Pending",
          files: [],
        };
    save(
      { visits: [...visits.filter((x) => x.id !== v.id), v] },
      old ? "Appointment rescheduled" : "Appointment requested",
    );
    navigate("/appointments");
  }
  return (
    <section className="panel narrow stack">
      <Link className="textlink" to="/appointments">
        <ArrowLeft />
        Appointments
      </Link>
      <h1>{old ? "Reschedule" : "Book appointment"}</h1>
      {user?.role !== "Patient" && (
        <label>
          Patient
          <select
            disabled={!!old}
            value={patient}
            onChange={(e) => P(demo ? +e.target.value : e.target.value)}
          >
            {people.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </label>
      )}
      <label>
        Doctor
        <select
          disabled={!!old}
          value={doc}
          onChange={(e) => {
            D(demo ? +e.target.value : e.target.value);
            T("");
          }}
        >
          {options.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name} · {d.specialty} · ₹{d.fee}
            </option>
          ))}
        </select>
      </label>
      <label>
        Visit date
        <input
          type="date"
          min={date(0)}
          value={day}
          onChange={(e) => {
            S(e.target.value);
            T("");
          }}
        />
      </label>
      <h3>Choose a time · IST</h3>
      <div className="slots">
        {!demo && !slots.length && <p>No open times</p>}
        {(demo ? times : slots).map((t) => (
          <button
            key={t}
            disabled={demo && !available(visits, doc, day + "T" + t)}
            className={time === t ? "btn" : "outline"}
            onClick={() => T(t)}
          >
            {displayTime("2026-01-01T" + t)}
          </button>
        ))}
      </div>
      <label>
        Reason for visit
        <textarea
          disabled={!!old && !demo}
          placeholder="Optional"
          maxLength={500}
          value={reason}
          onChange={(e) => R(e.target.value)}
        />
      </label>
      <button className="btn" disabled={!time} onClick={() => set(true)}>
        Review appointment
      </button>
      {review && (
        <Modal title="Review appointment" close={() => set(false)}>
          <div className="stack">
            <h3>
              {doctor.name} · ₹{doctor.fee}
            </h3>
            <p>{people.find((p) => p.id === patient)?.name}</p>
            <p>{format(new Date(start), "EEEE, MMM d, yyyy · h:mm a")} IST</p>
            <p>{reason}</p>
            <button className="btn" disabled={busy} onClick={book}>
              {old ? "Confirm reschedule" : "Confirm booking"}
            </button>
          </div>
        </Modal>
      )}
    </section>
  );
}
export function Details() {
  const raw = useParams().id!,
    id = demo ? Number(raw) : raw,
    v = useVisits().find((x) => x.id === id);
  const { user, visits, users, doctors, save } = useClinic(),
    [diagnosis, setDiagnosis] = useState(v?.diagnosis ?? ""),
    [notes, N] = useState(v?.notes || ""),
    [cancel, C] = useState(false);
  if (!v) return <p>Visit unavailable</p>;
  const d = doctors.find((x) => x.id === v.doctor)!,
    role = user!.role;
  function update(changes: Partial<Visit>, message: string) {
    if (!demo && v) {
      const url = "/appointments/" + v.id;
      if (changes.files) {
        const data = new FormData();
        data.append("appointmentId", String(v.id));
        data.append("file", changes.files.at(-1) as File);
        void mutate(api.post("/prescriptions", data), message);
      } else if (changes.status)
        void mutate(
          changes.status === "Cancelled"
            ? api.delete(url, { params: { version: v.version } })
            : api.patch(url + "/status", {
                status: changes.status,
                version: v.version,
              }),
          message,
        );
      else void mutate(api.put(url + "/record", { notes, diagnosis }), message);
      return;
    }
    save(
      { visits: visits.map((x) => (x.id === id ? { ...x, ...changes } : x)) },
      message,
    );
  }
  return (
    <section className="panel narrow stack">
      <Link to="/appointments" className="textlink">
        <ArrowLeft />
        Appointments
      </Link>
      <header className="between">
        <h2>Appointment details</h2>
        <span className={"badge " + v.status}>{v.status}</span>
      </header>
      <div className="flex items-center gap-4">
        <Avatar {...d} />
        <div>
          <h3>{d.name}</h3>
          <p>{d.specialty}</p>
        </div>
      </div>
      <h3>{format(new Date(v.start), "EEEE, MMM d, yyyy · h:mm a")} IST</h3>
      <p>Patient · {users.find((u) => u.id === v.patient)?.name}</p>
      {role !== "Receptionist" && v.reason && <p>{v.reason}</p>}
      {active(v) && (
        <div className="flex flex-wrap gap-3">
          {role !== "Patient" &&
            (v.status === "Pending" ? (
              <button
                className="btn"
                onClick={() =>
                  update({ status: "Confirmed" }, "Visit confirmed")
                }
              >
                Confirm visit
              </button>
            ) : (
              <>
                <button
                  className="btn"
                  onClick={() =>
                    update({ status: "Completed" }, "Visit completed")
                  }
                >
                  Complete visit
                </button>
                <button
                  className="outline"
                  onClick={() => update({ status: "NoShow" }, "Marked no-show")}
                >
                  Mark no-show
                </button>
              </>
            ))}
          {(role === "Patient" || role === "Receptionist") && (
            <Link className="outline" to={"/book?edit=" + id}>
              Reschedule
            </Link>
          )}
          {canCancel(v) ? (
            <button className="outline danger" onClick={() => C(true)}>
              Cancel appointment
            </button>
          ) : (
            <p>Cancellation closes two hours before the visit.</p>
          )}
        </div>
      )}
      {cancel && (
        <Modal title="Cancel this appointment?" close={() => C(false)}>
          <button
            className="btn"
            onClick={() => {
              if (canCancel(v))
                update({ status: "Cancelled" }, "Appointment cancelled");
              C(false);
            }}
          >
            Yes, cancel appointment
          </button>
        </Modal>
      )}
      {role === "Doctor" &&
      (demo
        ? v.status !== "Cancelled"
        : ["Confirmed", "Completed"].includes(v.status)) ? (
        <>
          {!demo && (
            <label>
              Diagnosis
              <input
                value={diagnosis}
                onChange={(e) => setDiagnosis(e.target.value)}
              />
            </label>
          )}
          <label>
            Visit notes
            <textarea value={notes} onChange={(e) => N(e.target.value)} />
          </label>
          <button
            className="outline"
            onClick={() => update({ notes }, "Notes saved")}
          >
            Save notes
          </button>
        </>
      ) : (
        role === "Patient" &&
        (v.notes || v.diagnosis) && (
          <>
            <h3>Visit notes</h3>
            <p>{v.diagnosis}</p>
            <p>{v.notes}</p>
          </>
        )
      )}
      {role !== "Receptionist" && (
        <>
          <h3>Prescriptions</h3>
          {v.files.map((f, i) => (
            <button className="textlink" onClick={() => download(f)} key={i}>
              <Download />
              {f.name}
            </button>
          ))}
          {!["NoShow", "Cancelled"].includes(v.status) && (
            <label className="upload">
              <Upload />
              Upload prescription · PDF, JPG or PNG up to 5 MB
              <input
                type="file"
                accept=".pdf,.jpg,.jpeg,.png"
                onChange={(e) => {
                  const f = e.target.files?.[0];
                  if (f) {
                    if (checkFile(f))
                      update({ files: [...v.files, f] }, "Prescription added");
                    else toast.error("Choose a PDF, JPG or PNG up to 5 MB");
                    e.target.value = "";
                  }
                }}
              />
            </label>
          )}
        </>
      )}
    </section>
  );
}
