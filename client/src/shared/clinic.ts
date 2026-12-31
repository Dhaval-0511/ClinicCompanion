import { downloadRemote } from "./api";
import { create } from "zustand";
import { addDays, format } from "date-fns";
import toast from "react-hot-toast";
export const day = (d: Date) => format(d, "yyyy-MM-dd");
export const today = () =>
  new Date(new Date().toLocaleString("en-US", { timeZone: "Asia/Kolkata" }));
export const date = (n: number) => day(addDays(today(), n));
export const times = Array.from(
  { length: 16 },
  (_, i) =>
    String(9 + Math.floor(i / 2)).padStart(2, "0") + (i % 2 ? ":30" : ":00"),
);
export const displayTime = (s: string) => format(new Date(s), "h:mm a");
export const roles = ["Patient", "Doctor", "Receptionist", "Admin"] as const;
export type Role = (typeof roles)[number];
export type User = {
  name: string;
  role: Role;
  id: string | number;
  email?: string;
  deleted?: boolean;
};
export type Doctor = {
  id: string | number;
  name: string;
  specialty: string;
  fee: number;
  deleted?: boolean;
};
export type Status =
  "Pending" | "Confirmed" | "Completed" | "NoShow" | "Cancelled";
export type Visit = {
  id: string | number;
  patient: string | number;
  doctor: string | number;
  start: string;
  status: Status;
  reason: string;
  notes?: string;
  files: (File | { id: string; name: string })[];
  version?: number;
  assignedTo?: string | number;
  diagnosis?: string;
};
export const active = (v: Visit) =>
  v.status === "Confirmed" || v.status === "Pending";
export function available(
  visits: Visit[],
  doctor: string | number,
  start: string,
) {
  return (
    times.includes(start.slice(11)) &&
    new Date(start) > today() &&
    !visits.some((v) => active(v) && v.doctor === doctor && v.start === start)
  );
}
export const canCancel = (v: Visit) =>
  active(v) && +new Date(v.start) - +today() >= 7200000;
export function permitted(user: User, v: Visit) {
  return user.role === "Patient"
    ? user.id === v.patient
    : user.role === "Doctor"
      ? user.id === (v.assignedTo ?? v.doctor)
      : true;
}
export const clinical = (u: User, v: Visit) =>
  permitted(u, v) && u.role !== "Receptionist";
const doctors: Doctor[] = [
  { id: 1, name: "Dr. Ananya Shah", specialty: "Cardiology", fee: 800 },
  { id: 2, name: "Dr. Rohan Mehta", specialty: "General Medicine", fee: 500 },
  { id: 3, name: "Dr. Neha Patel", specialty: "Dermatology", fee: 700 },
];
const users: User[] = [
  { id: 4, name: "Aarav Sharma", role: "Patient" },
  ...doctors.map((d) => ({ id: d.id, name: d.name, role: "Doctor" as const })),
  { id: 5, name: "Priya Desai", role: "Receptionist" },
  { id: 6, name: "Dhaval Prajapati", role: "Admin" },
  ...["Asha Patel", "Ravi Sen", "Aditya Roy", "Nina Rao"].map((name, i) => ({
    id: i + 7,
    name,
    role: "Patient" as const,
  })),
];
function visit(
  id: number,
  doctor: number,
  n: number,
  time: string,
  status: Status,
  reason: string,
  patient = 4,
): Visit {
  return {
    id,
    doctor,
    patient,
    start: date(n) + "T" + time,
    status,
    reason,
    files: [],
    ...(n < 0
      ? {
          notes:
            "Routine consultation completed. Follow-up at the next scheduled visit.",
          files: [
            new File(
              [
                "CARS • Demonstration only\n" +
                  reason +
                  "\nRoutine consultation completed.",
              ],
              reason + ".txt",
              { type: "text/plain" },
            ),
          ],
        }
      : {}),
  };
}
const visits = [
  visit(11, 1, 2, "10:30", "Confirmed", "Heart checkup"),
  visit(12, 2, 6, "14:00", "Pending", "General consultation"),
  visit(13, 3, -5, "11:00", "Completed", "Skin consultation"),
  visit(14, 1, -15, "12:30", "Completed", "Cardiology follow-up"),
  visit(15, 1, 0, "15:30", "Confirmed", "Routine checkup", 7),
];
type Clinic = {
  user: User | null;
  users: User[];
  doctors: Doctor[];
  visits: Visit[];
  specialties: string[];
  logs: string[];
  save: (changes: Partial<Clinic>, message: string) => void;
  switchUser: (user: User | null) => void;
};
export const useClinic = create<Clinic>((set) => ({
  users,
  user: null,
  doctors,
  visits,
  specialties: [
    ...doctors.map((d) => d.specialty),
    "Pediatrics",
    "Orthopedics",
  ],
  logs: [],
  save: (changes, message) => {
    set((s) => ({
      ...changes,
      logs: [
        format(today(), "HH:mm") + " · " + s.user?.role + " · " + message,
        ...s.logs,
      ],
    }));
    toast.success(message);
  },
  switchUser: (user) => {
    toast.dismiss();
    set({ user });
  },
}));
export function useVisits() {
  const { user, visits } = useClinic();
  return visits
    .filter((v) => user && permitted(user, v))
    .sort((a, b) => a.start.localeCompare(b.start));
}
export function checkFile(f: File) {
  return (
    f.size <= 5242880 &&
    /\.(pdf|jpe?g|png)$/i.test(f.name) &&
    ["application/pdf", "image/jpeg", "image/png"].includes(f.type)
  );
}
export function download(f: File | { id: string; name: string }) {
  if (!(f instanceof File)) {
    void downloadRemote(f);
    return;
  }
  const a = document.createElement("a");
  a.href = URL.createObjectURL(f);
  a.download = f.name;
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 3000);
}
