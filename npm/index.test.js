import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { tryExplain, validate } from "./index.js";

const fixtures = JSON.parse(readFileSync(new URL("../test-fixtures/unix-cron.json", import.meta.url), "utf8"));

for (const { expression, description, errorCode } of fixtures) {
  test(`shared Unix cron fixture: ${expression}`, () => {
    const validation = validate(expression);
    const result = tryExplain(expression);
    if (errorCode) {
      assert.equal(validation.valid, false);
      assert.equal(validation.error.code, errorCode);
      assert.deepEqual(result, { ok: false, error: validation.error });
      return;
    }

    assert.deepEqual(validation, { valid: true });
    assert.equal(result.ok, true);
    if (description) assert.equal(result.description, description);
  });
}

test("explains lists and named fields with case and whitespace normalization", () => {
  const result = tryExplain("  0 9\t* jan,mar mon,wed  ");
  assert.equal(result.ok, true);
  assert.match(result.description, /09:00 AM.*Monday and Wednesday.*January and March/);
});

test("normalizes zero-padded fields and accepts Sunday as 7", () => {
  const result = tryExplain("0 09 * * 0007");
  assert.equal(result.ok, true);
  assert.match(result.description, /09:00 AM.*Sunday/);
});

const invalidCases = [
  [null, "null_expression", "expression"],
  [" ", "empty_expression", "expression"],
  [42, "unsupported_syntax", "expression"],
  ["@daily", "unsupported_syntax", "expression"],
  ["0 0 * * ?", "unsupported_syntax", "expression"],
  ["0 0 0 * * 1", "invalid_part_count", "expression"],
  ["0 9 1 * MON", "unsupported_syntax", "expression"],
  ["0, 0 * * *", "invalid_field_value", "minute"],
  ["*/0 * * * *", "invalid_field_value", "minute"],
  ["5/10 * * * *", "invalid_field_value", "minute"],
  ["0 9 * JAN-NOV 1,,3", "invalid_field_value", "day-of-week"],
  ["0 9 * AUG-MAR 1", "invalid_range", "month"],
];

for (const [input, code, field] of invalidCases) {
  test(`rejects invalid input: ${String(input)}`, () => {
    const validation = validate(input);
    assert.equal(validation.valid, false);
    assert.equal(validation.error.code, code);
    assert.equal(validation.error.field, field);
    assert.deepEqual(tryExplain(input), { ok: false, error: validation.error });
  });
}
