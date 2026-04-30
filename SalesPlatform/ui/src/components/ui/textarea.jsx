import * as React from "react"

import { cn } from "@/lib/utils"

function Textarea({
  className,
  ...props
}) {
  return (
    <textarea
      data-slot="textarea"
      className={cn(
        "flex field-sizing-content min-h-20 w-full rounded-lg border border-white/10 bg-[var(--field)] px-3 py-2 text-sm transition-colors outline-none placeholder:text-slate-400 focus-visible:border-[rgba(18,86,215,0.55)] focus-visible:ring-2 focus-visible:ring-[rgba(18,86,215,0.28)] disabled:cursor-not-allowed disabled:bg-white/5 disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-2 aria-invalid:ring-destructive/20 dark:aria-invalid:border-destructive/50 dark:aria-invalid:ring-destructive/40 sm:min-h-24 sm:py-2.5",
        className
      )}
      {...props} />
  );
}

export { Textarea }
