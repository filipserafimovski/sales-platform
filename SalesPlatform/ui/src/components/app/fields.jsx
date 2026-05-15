import { CalendarDays } from "lucide-react";
import {
  Children,
  isValidElement,
  useEffect,
  useMemo,
  useState,
} from "react";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Input } from "@/components/ui/input";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  cn,
  formatDate,
  parseLocalDate,
  todayInputValue,
} from "@/lib/utils";

export function extractOptionLabel(node) {
  if (typeof node === "string" || typeof node === "number") {
    return String(node);
  }

  if (Array.isArray(node)) {
    return node.map(extractOptionLabel).join("");
  }

  if (isValidElement(node)) {
    return extractOptionLabel(node.props.children);
  }

  return "";
}

export function SelectField({
  children,
  className,
  defaultValue,
  name,
  onChange,
  onValueChange,
  placeholder = "Select an option",
  value,
  ...props
}) {
  const options = useMemo(
    () =>
      Children.toArray(children)
        .filter(isValidElement)
        .map((child) => ({
          label: extractOptionLabel(child.props.children),
          value: String(child.props.value ?? ""),
        })),
    [children]
  );
  const controlled = value !== undefined && value !== null;
  const [internalValue, setInternalValue] = useState(
    String(controlled ? value : defaultValue ?? options[0]?.value ?? "")
  );

  useEffect(() => {
    if (!controlled) {
      setInternalValue(String(defaultValue ?? options[0]?.value ?? ""));
    }
  }, [controlled, defaultValue, options]);

  const currentValue = controlled ? String(value ?? "") : internalValue;

  function handleValueChange(nextValue) {
    if (!controlled) {
      setInternalValue(nextValue);
    }

    onValueChange?.(nextValue);
    onChange?.({ target: { value: nextValue } });
  }

  return (
    <>
      {name ? <input type="hidden" name={name} value={currentValue} /> : null}
      <Select value={currentValue} onValueChange={handleValueChange} {...props}>
        <SelectTrigger className={cn("w-full justify-between bg-[var(--field)] text-white", className)}>
          <SelectValue placeholder={placeholder} />
        </SelectTrigger>
        <SelectContent className="border-white/10 bg-[var(--panel)] text-white">
          {options.map((option) => (
            <SelectItem key={`${name || "select"}-${option.value}`} value={option.value}>
              {option.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </>
  );
}

export function parseInputDate(value) {
  if (!value) {
    return undefined;
  }

  const [datePart] = String(value).split("T");
  const [year, month, day] = datePart.split("-").map(Number);

  if (!year || !month || !day) {
    return undefined;
  }

  return parseLocalDate(`${year}-${month}-${day}`);
}

export function formatInputDate(date) {
  if (!date) {
    return "";
  }

  const value = date instanceof Date ? date : new Date(date);
  const year = value.getFullYear();
  const month = String(value.getMonth() + 1).padStart(2, "0");
  const day = String(value.getDate()).padStart(2, "0");

  return `${year}-${month}-${day}`;
}

export function splitDateTimeValue(value) {
  const fallbackDate = todayInputValue();
  const fallbackTime = "10:00";
  const [rawDate, rawTime] = String(value || "").split("T");
  const date = rawDate || fallbackDate;
  const time = (rawTime || fallbackTime).slice(0, 5);

  return { date, time };
}

export function DatePickerField({
  allowEmpty = false,
  defaultValue,
  mode = "date",
  name,
  placeholder = "Select date",
  required = false,
}) {
  const initial =
    allowEmpty && !defaultValue
      ? { date: "", time: "10:00" }
      : splitDateTimeValue(defaultValue || (mode === "datetime" ? `${todayInputValue()}T10:00` : todayInputValue()));
  const [date, setDate] = useState(initial.date);
  const [time, setTime] = useState(initial.time);
  const [open, setOpen] = useState(false);
  const value = date ? (mode === "datetime" ? `${date}T${time}` : date) : "";

  return (
    <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_140px]">
      <input type="hidden" name={name} value={value} data-required={required ? "true" : undefined} />
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="outline"
            className="h-9 w-full justify-start gap-2 border-white/10 bg-[var(--field)] text-left text-sm font-normal text-white hover:bg-[var(--panel-soft-strong)]"
          >
            <CalendarDays className="h-4 w-4 text-[var(--accent-soft)]" />
            <span className="min-w-0 truncate">
              {date ? formatDate(parseInputDate(date)) : placeholder}
            </span>
          </Button>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-auto border-white/10 bg-[rgba(5,17,32,0.98)] p-2 text-white">
          <Calendar
            mode="single"
            selected={parseInputDate(date)}
            onSelect={(nextDate) => {
              if (nextDate) {
                setDate(formatInputDate(nextDate));
                setOpen(false);
              }
            }}
            className="text-white"
          />
        </PopoverContent>
      </Popover>
      {mode === "datetime" ? (
        <Input
          aria-label={`${name} time`}
          className="h-9 min-w-[8.75rem] bg-[var(--field)] pr-1 text-sm text-white"
          type="time"
          value={time}
          onChange={(event) => setTime(event.target.value || "00:00")}
        />
      ) : null}
    </div>
  );
}
