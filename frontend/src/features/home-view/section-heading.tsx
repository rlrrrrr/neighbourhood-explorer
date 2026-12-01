import type { ReactNode } from "react";

export function SectionHeading({ label, title }: { label: ReactNode; title: ReactNode }) {
  return (
    <h2 className="m-0">
      <span className="block text-sm font-semibold text-text-secondary">{label}</span>
      <span className="mt-2 block text-3xl leading-tight font-bold tracking-tight text-balance sm:text-5xl">
        {title}
      </span>
    </h2>
  );
}
