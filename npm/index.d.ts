export interface CronValidationError {
  code:
    | "null_expression"
    | "empty_expression"
    | "invalid_part_count"
    | "invalid_field_value"
    | "invalid_range"
    | "unsupported_syntax";
  message: string;
  field: "expression" | "minute" | "hour" | "day-of-month" | "month" | "day-of-week";
  value: string | null;
}

export type ValidationResult = { valid: true } | { valid: false; error: CronValidationError };
export type ExplainResult = { ok: true; description: string } | { ok: false; error: CronValidationError };

/** Check if an expression is in the supported five-field Unix cron subset. */
export function validate(expression: string | null | undefined): ValidationResult;

/** Describe a supported schedule in English or return a structured error. */
export function tryExplain(expression: string | null | undefined): ExplainResult;
