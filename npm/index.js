import cronstrue from "cronstrue";

const fields = [
  { name: "minute", min: 0, max: 59 },
  { name: "hour", min: 0, max: 23 },
  { name: "day-of-month", min: 1, max: 31 },
  {
    name: "month", min: 1, max: 12,
    names: ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"],
  },
  { name: "day-of-week", min: 0, max: 7, names: ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"] },
];

function invalid(code, message, field, value) {
  return { valid: false, error: { code, message, field, value } };
}

function readValue(token, { min, names }) {
  const position = names?.indexOf(token) ?? -1;
  if (position >= 0) return position + min;
  return /^[0-9]+$/.test(token) ? Number(token) : NaN;
}

function fieldError(value, field) {
  const badValue = () => invalid("invalid_field_value", `Invalid ${field.name} value '${value}'.`, field.name, value);
  const items = value.toUpperCase().split(",");
  const inBounds = (number) => number >= field.min && number <= field.max;

  for (const item of items) {
    const [base, step, ...extra] = item.split("/");
    const bounds = base.split("-");
    if (extra.length || bounds.length > 2) return badValue();

    if (step !== undefined) {
      const count = /^[0-9]+$/.test(step) ? Number(step) : 0;
      if (count < 1 || count > field.max - field.min + 1 || (base !== "*" && bounds.length !== 2)) {
        return badValue();
      }
    }

    if (base === "*") {
      if (items.length !== 1) return badValue();
      continue;
    }

    const start = readValue(bounds[0], field);
    if (bounds.length === 1) {
      if (!inBounds(start)) return badValue();
      continue;
    }

    const end = readValue(bounds[1], field);
    if (!inBounds(start) || !inBounds(end) || start > end) {
      return invalid("invalid_range", `Invalid ${field.name} range '${base}'.`, field.name, value);
    }
  }
}

function parse(expression) {
  if (expression == null) {
    return invalid("null_expression", "Provide a cron expression.", "expression", null);
  }
  if (typeof expression !== "string") {
    return invalid("unsupported_syntax", "Expected a string cron expression.", "expression", null);
  }
  const input = expression.trim();
  if (!input) {
    return invalid("empty_expression", "Provide a non-empty cron expression.", "expression", expression);
  }
  if (input.startsWith("@") || /[?#]/.test(input)) {
    return invalid("unsupported_syntax", "Only five-field Unix cron is supported.", "expression", expression);
  }

  const parts = input.split(/\s+/);
  if (parts.length !== fields.length) {
    return invalid("invalid_part_count", `Expected 5 fields, received ${parts.length}.`, "expression", expression);
  }
  for (const [index, field] of fields.entries()) {
    const failure = fieldError(parts[index], field);
    if (failure) return failure;
  }
  if (parts[2] !== "*" && parts[4] !== "*") {
    return invalid("unsupported_syntax", "Use '*' in at least one of the two day fields.", "expression", expression);
  }
  const normalized = parts.join(" ").toUpperCase().replace(/[0-9]+/g, (digits) => String(Number(digits)));
  return { valid: true, normalized };
}

export function validate(expression) {
  const result = parse(expression);
  return result.valid ? { valid: true } : result;
}

export function tryExplain(expression) {
  const result = parse(expression);
  if (!result.valid) return { ok: false, error: result.error };

  try {
    const description = cronstrue.toString(result.normalized);
    return { ok: true, description };
  } catch {
    return {
      ok: false,
      error: invalid("unsupported_syntax", "This schedule could not be described.", "expression", expression).error,
    };
  }
}
