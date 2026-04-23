import * as DialogPrimitive from "@radix-ui/react-dialog";
import { Slot } from "@radix-ui/react-slot";
import { cva } from "class-variance-authority";
import { X } from "lucide-react";
import { forwardRef } from "react";
import { cn } from "../lib/utils";

const buttonVariants = cva(
  "inline-flex shrink-0 items-center justify-center gap-2 whitespace-nowrap rounded-full text-sm font-medium transition disabled:pointer-events-none disabled:opacity-50",
  {
    defaultVariants: {
      size: "default",
      variant: "default",
    },
    variants: {
      size: {
        default: "h-11 px-5",
        icon: "h-10 w-10",
        sm: "h-9 px-3.5 text-xs",
      },
      variant: {
        default:
          "bg-[var(--accent)] text-[var(--accent-foreground)] shadow-[0_14px_30px_rgba(26,105,255,0.28)] hover:bg-[var(--accent-strong)]",
        ghost: "bg-transparent text-[var(--muted-foreground)] hover:bg-white/6 hover:text-white",
        outline:
          "border border-white/12 bg-white/4 text-white hover:border-white/18 hover:bg-white/8",
        subtle:
          "bg-[var(--panel-soft)] text-white hover:bg-[var(--panel-soft-strong)]",
      },
    },
  }
);

export function Button({ asChild = false, className, size, variant, ...props }) {
  const Comp = asChild ? Slot : "button";
  return <Comp className={cn(buttonVariants({ className, size, variant }))} {...props} />;
}

export function Card({ className, ...props }) {
  return (
    <div
      className={cn(
        "min-w-0 rounded-[28px] border border-white/10 bg-[var(--panel)] shadow-[0_24px_60px_rgba(4,9,24,0.28)]",
        className
      )}
      {...props}
    />
  );
}

export function CardHeader({ className, ...props }) {
  return <div className={cn("space-y-2 px-6 pb-0 pt-6", className)} {...props} />;
}

export function CardTitle({ className, ...props }) {
  return (
    <h2
      className={cn("font-['Iowan_Old_Style','Georgia',serif] text-xl font-semibold text-white", className)}
      {...props}
    />
  );
}

export function CardDescription({ className, ...props }) {
  return <p className={cn("text-sm text-[var(--muted-foreground)]", className)} {...props} />;
}

export function CardContent({ className, ...props }) {
  return <div className={cn("min-w-0 px-6 py-6", className)} {...props} />;
}

const inputClassName =
  "flex h-11 w-full rounded-2xl border border-white/10 bg-[var(--field)] px-4 text-sm text-white outline-none transition placeholder:text-[var(--muted-foreground)] focus:border-[var(--accent)] focus:ring-2 focus:ring-[color:rgba(26,105,255,0.24)]";

export const Input = forwardRef(function Input({ className, ...props }, ref) {
  return <input ref={ref} className={cn(inputClassName, className)} {...props} />;
});

export const Textarea = forwardRef(function Textarea({ className, ...props }, ref) {
  return (
    <textarea
      ref={ref}
      className={cn(
        "flex min-h-28 w-full rounded-3xl border border-white/10 bg-[var(--field)] px-4 py-3 text-sm text-white outline-none transition placeholder:text-[var(--muted-foreground)] focus:border-[var(--accent)] focus:ring-2 focus:ring-[color:rgba(26,105,255,0.24)]",
        className
      )}
      {...props}
    />
  );
});

export function SelectField({ className, ...props }) {
  return (
    <select
      className={cn(inputClassName, "appearance-none truncate pr-10", className)}
      {...props}
    />
  );
}

export function Label({ className, ...props }) {
  return <label className={cn("mb-2 block text-sm font-medium text-white", className)} {...props} />;
}

const badgeVariants = cva(
  "inline-flex items-center rounded-full px-2.5 py-1 text-xs font-medium uppercase tracking-[0.14em]",
  {
    defaultVariants: {
      variant: "neutral",
    },
    variants: {
      variant: {
        accent: "bg-[color:rgba(26,105,255,0.16)] text-[var(--accent-soft)]",
        danger: "bg-[color:rgba(238,109,94,0.16)] text-[var(--danger)]",
        neutral: "bg-white/8 text-[var(--muted-foreground)]",
        success: "bg-[color:rgba(66,185,131,0.16)] text-[var(--success)]",
      },
    },
  }
);

export function Badge({ className, variant, ...props }) {
  return <span className={cn(badgeVariants({ className, variant }))} {...props} />;
}

export function Skeleton({ className, ...props }) {
  return (
    <div
      className={cn("animate-pulse rounded-2xl bg-[linear-gradient(110deg,rgba(255,255,255,0.06),rgba(255,255,255,0.12),rgba(255,255,255,0.06))] bg-[length:200%_100%]", className)}
      {...props}
    />
  );
}

export function DataShell({ children, loading, skeleton, title }) {
  if (loading) {
    return skeleton;
  }

  return children;
}

export const Dialog = DialogPrimitive.Root;
export const DialogTrigger = DialogPrimitive.Trigger;
export const DialogClose = DialogPrimitive.Close;

export function DialogContent({ children, className, ...props }) {
  return (
    <DialogPrimitive.Portal>
      <DialogPrimitive.Overlay className="fixed inset-0 z-50 bg-[rgba(2,8,20,0.72)] backdrop-blur-sm" />
      <DialogPrimitive.Content
        className={cn(
          "fixed left-1/2 top-1/2 z-50 w-[min(92vw,760px)] -translate-x-1/2 -translate-y-1/2 rounded-[32px] border border-white/10 bg-[var(--panel-strong)] p-6 shadow-[0_30px_120px_rgba(0,0,0,0.45)] outline-none",
          className
        )}
        {...props}
      >
        {children}
        <DialogPrimitive.Close className="absolute right-5 top-5 rounded-full p-2 text-[var(--muted-foreground)] transition hover:bg-white/6 hover:text-white">
          <X className="h-4 w-4" />
        </DialogPrimitive.Close>
      </DialogPrimitive.Content>
    </DialogPrimitive.Portal>
  );
}

export function DialogHeader({ className, ...props }) {
  return <div className={cn("mb-6 space-y-2", className)} {...props} />;
}

export function DialogTitle({ className, ...props }) {
  return (
    <DialogPrimitive.Title
      className={cn("font-['Iowan_Old_Style','Georgia',serif] text-2xl font-semibold text-white", className)}
      {...props}
    />
  );
}

export function DialogDescription({ className, ...props }) {
  return <DialogPrimitive.Description className={cn("text-sm text-[var(--muted-foreground)]", className)} {...props} />;
}

export function SectionHeading({ eyebrow, title, description, action }) {
  return (
    <div className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
      <div className="min-w-0 space-y-2">
        {eyebrow ? (
          <p className="text-[11px] uppercase tracking-[0.24em] text-[var(--muted-foreground)]">
            {eyebrow}
          </p>
        ) : null}
        <h1 className="font-['Iowan_Old_Style','Georgia',serif] text-3xl font-semibold text-white md:text-4xl">
          {title}
        </h1>
        {description ? <p className="max-w-3xl text-sm text-[var(--muted-foreground)]">{description}</p> : null}
      </div>
      {action ? <div className="min-w-0 md:shrink-0">{action}</div> : null}
    </div>
  );
}
