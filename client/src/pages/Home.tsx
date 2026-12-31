import { useEffect, useState, type ReactNode } from "react";
import { Link, useLocation } from "react-router-dom";
import {
  ArrowRight,
  ArrowUpRight,
  Baby,
  Bone,
  CalendarDays,
  ChevronDown,
  HeartPulse,
  Menu,
  Moon,
  Search,
  Sparkles,
  Stethoscope,
  Sun,
  X,
  Brain,
  Eye,
} from "lucide-react";
import { all, demo } from "../shared/api";
import { useClinic, type Doctor } from "../shared/clinic";
import { Avatar, Modal } from "../shared/ui";
import "./home.css";

const {
  VITE_CLINIC_PHONE: phone,
  VITE_CLINIC_EMAIL: email,
  VITE_CLINIC_ADDRESS: address,
  VITE_CLINIC_HOURS: hours,
} = import.meta.env;
const contact = phone || email || address || hours;
const links = [
  ["home", "Home"],
  ["specialties", "Specialties"],
  ["doctors", "Doctors"],
  ["about", "About us"],
  ["faq", "FAQs"],
  ...(contact ? [["contact", "Contact"]] : []),
];
const steps = [
  ["Find a doctor", "Browse by specialty or search for your doctor by name."],
  [
    "Choose a time",
    "Sign in or register, then pick an available date and time.",
  ],
  [
    "Confirm your visit",
    "Add a reason for your visit and check the details before you confirm.",
  ],
];
const faq = [
  [
    "Can I browse without an account?",
    "Yes. You can explore specialties and doctors here. Sign in or register when you’re ready to check appointment times.",
  ],
  [
    "When can I see my doctor?",
    "Choose Check availability on a doctor’s card. After you sign in, select a date to see available times for that doctor.",
  ],
  [
    "How do I change or cancel a visit?",
    "Sign in and open Appointments. Select your upcoming visit to see the available rescheduling and cancellation options.",
  ],
  [
    "Where can I find my prescription?",
    "Open Medical records after signing in. Select the completed visit to see the prescription and notes your doctor has shared.",
  ],
];
const info = {
  Privacy:
    "Your account contains personal and health information. Use your own account and sign out on shared devices. The clinic uses your appointment details to arrange your care. Only share information needed for your visit.",
  "Terms of use":
    "Use this website to arrange visits and view your own records. Keep your details accurate and protect your sign-in credentials. This website is for scheduled care and does not handle emergencies.",
};
function specialtyIcon(name: string) {
  if (/cardio/i.test(name)) return HeartPulse;
  if (/derma/i.test(name)) return Sparkles;
  if (/orth/i.test(name)) return Bone;
  if (/p(ae|e)diat/i.test(name)) return Baby;
  if (/neur/i.test(name)) return Brain;
  if (/ophth/i.test(name)) return Eye;
  return Stethoscope;
}
async function directory() {
  if (demo) return useClinic.getState();
  const [doctors, specs] = await Promise.all([
    all<Doctor>("/doctors"),
    all<{ name: string }>("/specializations"),
  ]);
  return { doctors, specialties: specs.map((s) => s.name) };
}
export function Home({
  brand,
  dark,
  toggle,
}: {
  brand: ReactNode;
  dark: boolean;
  toggle: () => void;
}) {
  const [menu, open] = useState(false),
    [specialty, filter] = useState(""),
    [name, search] = useState(""),
    [modal, show] = useState<keyof typeof info>(),
    [attempt, retry] = useState(0);
  const [data, setData] = useState<{
      doctors: Doctor[];
      specialties: string[];
    } | null>(),
    { hash } = useLocation();
  useEffect(() => {
    let live = true;
    directory()
      .then((result) => {
        if (live) setData(result);
      })
      .catch(() => {
        if (live) setData(null);
      });
    return () => {
      live = false;
    };
  }, [attempt]);
  useEffect(() => {
    if (hash) document.getElementById(hash.slice(1))?.scrollIntoView();
  }, [hash]);
  const doctors = data?.doctors.filter((d) => !d.deleted) ?? [];
  const choices =
    data?.specialties.filter((s) => doctors.some((d) => d.specialty === s)) ??
    [];
  const matches = doctors.filter(
    (d) =>
      (!specialty || specialty === d.specialty) &&
      d.name.toLowerCase().includes(name.trim().toLowerCase()),
  );
  function choose(s: string) {
    filter(s);
    search("");
  }
  return (
    <div id="home" className={"app public-site" + (dark ? " dark" : "")}>
      <header
        onKeyDown={(e) => {
          if (e.key === "Escape") open(false);
        }}
      >
        <div className="wrap public-bar">
          {brand}
          <div
            role="navigation"
            id="public-links"
            className={menu ? "expanded" : ""}
          >
            {links.map(([id, title]) => (
              <a
                key={id}
                href={"#" + id}
                aria-current={
                  (hash || "#home") === "#" + id ? "location" : undefined
                }
                onClick={() => open(false)}
              >
                {title}
              </a>
            ))}
          </div>
          <button
            className="icon"
            aria-label={dark ? "Light mode" : "Dark mode"}
            onClick={toggle}
          >
            {dark ? <Sun /> : <Moon />}
          </button>
          <Link className="textlink" to="/sign-in">
            Sign in
          </Link>
          <Link className="btn" to="/sign-up">
            Register <ArrowUpRight />
          </Link>
          <button
            className="icon menu-toggle"
            aria-expanded={menu}
            aria-controls="public-links"
            aria-label="Menu"
            onClick={() => open(!menu)}
          >
            {menu ? <X /> : <Menu />}
          </button>
        </div>
      </header>
      <main>
        <section className="welcome">
          <div className="wrap">
            <div className="kicker">
              <HeartPulse size={22} /> Welcome to CARS
            </div>
            <h1>
              Your health,
              <br />
              <em>our priority.</em>
            </h1>
            <p>
              Find the right doctor, choose a time that works for you and book
              your clinic visit in just a few steps.
            </p>
            <div className="actions">
              <Link to="/sign-in?book=1" className="btn">
                <CalendarDays /> Book appointment
              </Link>
              <a href="#doctors" className="outline">
                Explore doctors <ArrowRight />
              </a>
            </div>
          </div>
        </section>
        <section className="wrap block-section" id="specialties">
          <div className="between">
            <h2>Browse by specialty</h2>
            <a href="#doctors" className="textlink" onClick={() => choose("")}>
              View all doctors <ArrowRight />
            </a>
          </div>
          {choices.length > 0 ? (
            <div className="specialty-list">
              {choices.map((s) => {
                const Icon = specialtyIcon(s);
                return (
                  <a href="#doctors" key={s} onClick={() => choose(s)}>
                    <span>
                      <Icon />
                    </span>
                    {s}
                    <ArrowUpRight size={17} />
                  </a>
                );
              })}
            </div>
          ) : (
            <div role="status" className="mt-5">
              {data === undefined ? (
                "Loading specialties…"
              ) : data === null ? (
                <button
                  className="outline"
                  onClick={() => {
                    setData(undefined);
                    retry(attempt + 1);
                  }}
                >
                  Directory unavailable · Retry
                </button>
              ) : (
                "No specialties available."
              )}
            </div>
          )}
        </section>
        <section id="doctors">
          <div className="wrap block-section">
            <div className="between">
              <h2>Meet our doctors</h2>
              <div className="doctor-search">
                <label>
                  <Search size={18} />
                  <input
                    type="search"
                    aria-label="Search doctors"
                    placeholder="Search doctors"
                    value={name}
                    onChange={(e) => search(e.target.value)}
                  />
                </label>
                <select
                  aria-label="Specialty"
                  value={specialty}
                  onChange={(e) => filter(e.target.value)}
                >
                  <option value="">All specialties</option>
                  {choices.map((s) => (
                    <option key={s}>{s}</option>
                  ))}
                </select>
              </div>
            </div>
            <div className="cards">
              {matches.map((d) => (
                <article key={d.id} className="panel stack">
                  <Avatar id={d.id} name={d.name} />
                  <div>
                    <h3>{d.name}</h3>
                    <p>{d.specialty}</p>
                  </div>
                  <Link
                    className="textlink"
                    to={"/sign-in?book=1&doctor=" + encodeURIComponent(d.id)}
                  >
                    Check availability <ArrowRight />
                  </Link>
                </article>
              ))}
            </div>
            {data && matches.length === 0 && (
              <p role="status">
                No doctors found.{" "}
                <button className="textlink" onClick={() => choose("")}>
                  Clear filters
                </button>
              </p>
            )}
          </div>
        </section>
        <section className="wrap block-section">
          <h2>How to book a visit</h2>
          <div className="steps">
            {steps.map(([title, body], i) => (
              <div key={title}>
                <span>0{i + 1}</span>
                <h3>{title}</h3>
                <p>{body}</p>
              </div>
            ))}
          </div>
        </section>
        <section id="about" className="wrap">
          <h2>About CARS</h2>
          <p>
            We want every visit to feel easier to plan. Choose a doctor who fits
            your needs, manage appointments around your schedule and keep your
            visit history and prescriptions together in your private account.
          </p>
          <Link to="/sign-up" className="btn">
            Register <ArrowRight />
          </Link>
        </section>
        <section className="wrap block-section questions" id="faq">
          <h2>Frequently asked questions</h2>
          <div>
            {faq.map(([title, body]) => (
              <details key={title}>
                <summary>
                  {title}
                  <ChevronDown size={18} />
                </summary>
                <p>{body}</p>
              </details>
            ))}
          </div>
        </section>
        {contact && (
          <section className="wrap stack mb-10" id="contact">
            <h2>Contact the clinic</h2>
            {phone && <a href={"tel:" + phone}>{phone}</a>}
            {email && <a href={"mailto:" + email}>{email}</a>}
            {hours && <p>{hours}</p>}
            {address && (
              <a
                className="textlink"
                href={
                  "https://maps.google.com/?q=" + encodeURIComponent(address)
                }
              >
                {address} <ArrowUpRight />
              </a>
            )}
          </section>
        )}
      </main>
      <footer>
        <div className="wrap between">
          {brand}
          <p>© {new Date().getFullYear()} CARS</p>
          <a href="#doctors">Doctors</a>
          <a href="#faq">FAQs</a>
          <button onClick={() => show("Privacy")}>Privacy</button>
          <button onClick={() => show("Terms of use")}>Terms of use</button>
        </div>
      </footer>
      {modal && (
        <Modal title={modal} close={() => show(undefined)}>
          <p>{info[modal]}</p>
        </Modal>
      )}
    </div>
  );
}
