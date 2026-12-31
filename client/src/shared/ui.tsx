import { useEffect, useRef, type ReactNode } from "react";
import { X, Plus, ChevronRight, Clock3, CalendarDays } from "lucide-react";
import { format } from "date-fns";
import { Link } from "react-router-dom";
import { useClinic, displayTime, type Visit } from "./clinic";
export function Avatar({ id, name }: { id: number | string; name: string }) {
  return (
    <span className={"avatar person" + id} aria-hidden>
      {typeof id === "string" || id > 4
        ? name
            .split(" ")
            .map((n) => n[0])
            .slice(0, 2)
            .join("")
        : null}
    </span>
  );
}
export function Modal({
  title,
  close,
  children,
}: {
  title: string;
  close: () => void;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const d = ref.current!;
    d.showModal();
    return () => d.close();
  }, []);
  return (
    <dialog
      ref={ref}
      onCancel={close}
      aria-label={title}
      onClick={(e) => {
        if (e.target === ref.current) close();
      }}
    >
      <div className="p-6">
        <header className="between mb-5">
          <h2>{title}</h2>
          <button className="icon" aria-label="Close" onClick={close}>
            <X />
          </button>
        </header>
        {children}
      </div>
    </dialog>
  );
}
export function Book({ to = "/book" }: { to?: string }) {
  return (
    <Link className="btn" to={to}>
      <Plus size={19} />
      Book appointment
    </Link>
  );
}
export function VisitRow({ v }: { v: Visit }) {
  const { doctors, users, user } = useClinic();
  const d = doctors.find((d) => d.id === v.doctor)!;
  const p = users.find((p) => p.id === v.patient)!;
  const patient = user?.role === "Patient";
  return (
    <Link to={"/visit/" + v.id} className="visit">
      <Avatar id={patient ? d.id : p.id} name={patient ? d.name : p.name} />
      <div className="flex-1 min-w-0">
        <div className="flex items-center flex-wrap gap-2">
          <h3>{patient ? d.name : p.name}</h3>
          <span className={"badge " + v.status}>
            {v.status === "NoShow" ? "No show" : v.status}
          </span>
        </div>
        <p>{patient ? d.specialty : d.name + " · " + d.specialty}</p>
        <div className="when">
          <span>
            <CalendarDays />
            {format(new Date(v.start), "EEE, MMM d, yyyy")}
          </span>
          <span>
            <Clock3 />
            {displayTime(v.start)}
          </span>
        </div>
      </div>
      <ChevronRight className="arrow" />
    </Link>
  );
}
export function Empty({ children }: { children: ReactNode }) {
  return <p className="text-center py-8">{children}</p>;
}
