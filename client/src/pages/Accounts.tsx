import { useState } from "react";

import toast from "react-hot-toast";
import { useClinic, type User, roles } from "../shared/clinic";
import { Modal, Empty } from "../shared/ui";
export function Admin() {
  const { user, users, doctors, specialties, save, logs, visits } = useClinic(),
    [tab, set] = useState("Doctors"),
    [edit, E] = useState<User>(),
    [q, Q] = useState("");
  const list = users.filter(
    (u) =>
      (tab === "Deleted"
        ? u.deleted
        : !u.deleted && (tab === "Users" || u.role + "s" === tab)) &&
      u.name.toLowerCase().includes(q.toLowerCase()),
  );
  const doc = doctors.find((d) => d.id === edit?.id);
  function toggle(u: User) {
    if (
      !u.deleted &&
      visits.some(
        (v) =>
          (v.patient === u.id || v.doctor === u.id) &&
          ["Pending", "Confirmed"].includes(v.status),
      )
    ) {
      toast.error("Resolve active appointments first");
      return;
    }
    save(
      {
        users: users.map((x) =>
          x.id === u.id ? { ...x, deleted: !x.deleted } : x,
        ),
        doctors: doctors.map((x) =>
          x.id === u.id ? { ...x, deleted: !x.deleted } : x,
        ),
      },
      u.deleted ? "Account restored" : "Account moved to deleted",
    );
  }
  return (
    <>
      <h1>Clinic management</h1>
      <div className="tools">
        {["Doctors", "Patients", "Users", "Specialties", "Deleted", "Logs"].map(
          (t) => (
            <button
              className={tab === t ? "btn" : "outline"}
              key={t}
              onClick={() => {
                set(t);
                Q("");
              }}
            >
              {t}
            </button>
          ),
        )}
      </div>
      <section className="panel stack">
        {tab === "Logs" ? (
          logs.length ? (
            logs.map((l, i) => <p key={i}>{l}</p>)
          ) : (
            <Empty>No activity yet</Empty>
          )
        ) : tab === "Specialties" ? (
          <>
            {specialties.map((s) => (
              <h3 key={s}>{s}</h3>
            ))}
            <form
              className="tools"
              onSubmit={(e) => {
                e.preventDefault();
                const s = String(
                  new FormData(e.currentTarget).get("spec"),
                ).trim();
                if (s && !specialties.includes(s)) {
                  save({ specialties: [...specialties, s] }, "Specialty added");
                  e.currentTarget.reset();
                }
              }}
            >
              <input required placeholder="New specialty" name="spec" />
              <button className="btn">Add specialty</button>
            </form>
          </>
        ) : (
          <>
            <input
              placeholder="Search by name"
              value={q}
              onChange={(e) => Q(e.target.value)}
            />
            {tab !== "Deleted" && (
              <button
                className="btn"
                onClick={() =>
                  E({
                    id: 0,
                    name: "",
                    role: tab === "Doctors" ? "Doctor" : "Patient",
                  })
                }
              >
                Add account
              </button>
            )}
            {list.map((u) => (
              <div key={u.id} className="between">
                <div>
                  <h3>{u.name}</h3>
                  <p>{u.role}</p>
                </div>
                <div className="flex gap-2">
                  {!u.deleted && (
                    <button className="outline" onClick={() => E(u)}>
                      Edit
                    </button>
                  )}
                  {u.id !== user?.id && (
                    <button
                      className="outline"
                      onClick={() => {
                        if (
                          confirm(
                            (u.deleted ? "Restore " : "Soft delete ") +
                              u.name +
                              "?",
                          )
                        )
                          toggle(u);
                      }}
                    >
                      {u.deleted ? "Restore" : "Delete"}
                    </button>
                  )}
                </div>
              </div>
            ))}
            {!list.length && <Empty>No matching accounts</Empty>}
          </>
        )}
      </section>
      {edit && (
        <Modal
          title={edit.id ? "Edit account" : "Add account"}
          close={() => E(undefined)}
        >
          <form
            key={edit.id}
            className="stack"
            onSubmit={(e) => {
              e.preventDefault();
              const data = new FormData(e.currentTarget),
                name = String(data.get("name")).trim();
              if (!name) return;
              const u = { ...edit, name, id: edit.id || Date.now() },
                d = {
                  id: u.id,
                  name,
                  specialty: String(data.get("spec")),
                  fee: Number(data.get("fee")),
                };
              save(
                {
                  users: [...users.filter((x) => x.id !== u.id), u],
                  doctors:
                    u.role === "Doctor"
                      ? [...doctors.filter((x) => x.id !== u.id), d]
                      : doctors,
                  ...(u.id === user?.id ? { user: u } : {}),
                },
                "Account saved",
              );
              E(undefined);
            }}
          >
            <label>
              Name
              <input name="name" required defaultValue={edit.name} />
            </label>
            <label>
              Role
              <select
                disabled={!!edit.id}
                value={edit.role}
                onChange={(e) =>
                  E({ ...edit, role: e.target.value as User["role"] })
                }
              >
                {roles.map((r) => (
                  <option key={r}>{r}</option>
                ))}
              </select>
            </label>
            {edit.role === "Doctor" && (
              <>
                <label>
                  Specialty
                  <select name="spec" defaultValue={doc?.specialty}>
                    {specialties.map((s) => (
                      <option key={s}>{s}</option>
                    ))}
                  </select>
                </label>
                <label>
                  Fee (₹)
                  <input
                    name="fee"
                    type="number"
                    required
                    min="0"
                    defaultValue={doc?.fee}
                  />
                </label>
              </>
            )}
            <button className="btn">Save account</button>
          </form>
        </Modal>
      )}
    </>
  );
}
