import axios from "axios";
import { format } from "date-fns";
import {
  useClinic,
  type Doctor,
  type Status,
  type User,
  type Visit,
} from "./clinic";
import toast from "react-hot-toast";
export const demo = import.meta.env.MODE === "demo" && import.meta.env.DEV;
export const api = axios.create({
  baseURL: "/api/v1",
  headers: { "X-CARS": "1" },
  timeout: 15000,
});
type Session = { user: User; accessToken: string };
let token = "",
  generation = 0;
let refresh: Promise<User> | undefined;
function session(data: Session) {
  token = data.accessToken;
  sessionStorage.setItem("cars.signedIn", "1");
  return data.user;
}
function clear() {
  token = "";
  generation++;
  sessionStorage.removeItem("cars.signedIn");
  useClinic.setState({
    user: null,
    users: [],
    doctors: [],
    visits: [],
    logs: [],
    specialties: [],
  });
}
export async function logout() {
  clear();
  await api
    .post("/auth/logout")
    .catch(() => toast.error("Unable to revoke session. Close this browser."));
}
function renew() {
  const gen = generation;
  return (refresh ??= api
    .post<Session>("/auth/refresh")
    .then((r) => {
      if (gen !== generation) throw Error("Session ended");
      return session(r.data);
    })
    .catch((err) => {
      if (gen === generation) clear();
      throw err;
    })
    .finally(() => (refresh = undefined)));
}
api.interceptors.request.use((config) => {
  if (token) config.headers.Authorization = "Bearer " + token;
  return config;
});
api.interceptors.response.use(
  (r) => r,
  async (err) => {
    const req = err.config;
    if (
      err.response?.status === 401 &&
      token &&
      req &&
      !req.retry &&
      !req.url.startsWith("/auth/")
    ) {
      req.retry = true;
      if (req.headers.Authorization === "Bearer " + token) await renew();
      return api(req);
    }
    throw Error(
      err.response?.status === 429
        ? "Too many requests. Try again in " +
            (err.response.headers["retry-after"] ?? 60) +
            " seconds."
        : (err.response?.data?.title ??
            "Unable to reach the clinic. Please check your connection."),
    );
  },
);
export async function sign(path: string, body: object) {
  const user = session((await api.post<Session>("/auth/" + path, body)).data);
  await load(user);
  return user;
}
export async function boot() {
  if (
    !sessionStorage.getItem("cars.signedIn") ||
    location.pathname === "/reset-password"
  )
    return;
  try {
    await load(await renew());
  } catch {
    clear();
  }
}
export async function all<T>(path: string) {
  const rows: T[] = [];
  for (let n = 1; ; n++) {
    const { data } = await api.get<{ items: T[]; total: number }>(path, {
      params: { pageNumber: n, pageSize: 50 },
    });
    rows.push(...data.items);
    if (rows.length >= data.total || !data.items.length) return rows;
  }
}
type Row = {
  id: string;
  doctorId: string;
  patientId: string;
  patient: string;
  doctor: string;
  status: Status;
  reason: string;
  startTime: string;
  version: number;
};
type RecordRow = { appointmentId: string; notes?: string; diagnosis?: string };
export type Attachment = {
  id: string;
  appointmentId: string;
  fileName: string;
};
export function localStamp(utc: string) {
  return format(
    new Date(
      new Date(utc).toLocaleString("en-US", { timeZone: "Asia/Kolkata" }),
    ),
    "yyyy-MM-dd'T'HH:mm",
  );
}
export async function load(user: User) {
  const gen = generation;
  const staff = ["Receptionist", "Admin"].includes(user.role);
  const [docs, specs, patients, rows, records, files] = await Promise.all([
    all<Doctor>("/doctors"),
    all<{ name: string }>("/specializations"),
    staff ? all<User>("/patients") : [],
    all<Row>("/appointments"),
    staff ? [] : all<RecordRow>("/records"),
    user.role === "Receptionist" ? [] : all<Attachment>("/prescriptions"),
  ]);
  if (gen !== generation) return;
  const users: User[] = patients.map((p) => ({ ...p, role: "Patient" }));
  users.push(user);
  const visits = rows.map((r): Visit => {
    const record = records.find((n) => n.appointmentId === r.id);
    const patient = user.role === "Patient" ? user.id : r.patientId;
    if (!users.some((p) => p.id === patient))
      users.push({ id: patient, role: "Patient", name: r.patient });
    if (!docs.some((d) => d.id === r.doctorId))
      docs.push({
        id: r.doctorId,
        name: r.doctor,
        specialty: "Archived",
        fee: 0,
        deleted: true,
      });
    return {
      id: r.id,
      doctor: r.doctorId,
      assignedTo: user.role === "Doctor" ? user.id : undefined,
      patient,
      status: r.status,
      start: localStamp(r.startTime),
      version: r.version,
      reason: r.reason ?? "",
      notes: record?.notes,
      diagnosis: record?.diagnosis,
      files: files
        .filter((f) => f.appointmentId === r.id)
        .map((f) => ({ id: f.id, name: f.fileName })),
    };
  });
  useClinic.setState({
    users,
    doctors: docs,
    visits,
    user,
    specialties: specs.map((s) => s.name),
  });
}
export async function mutate(request: Promise<unknown>, message: string) {
  const user = useClinic.getState().user;
  try {
    await request;
  } catch (e) {
    toast.error((e as Error).message);
    return false;
  }
  if (user && useClinic.getState().user?.id === user.id) {
    try {
      await load(user);
      toast.success(message);
    } catch {
      toast.error("Saved. Reload to see the latest information.");
    }
  }
  return true;
}
export async function downloadRemote(file: { id: string; name: string }) {
  try {
    const { data } = await api.get<Blob>(
      "/prescriptions/" + file.id + "/download",
      { responseType: "blob" },
    );
    const a = document.createElement("a");
    a.href = URL.createObjectURL(data);
    a.download = file.name;
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 3000);
  } catch (e) {
    toast.error((e as Error).message);
  }
}
