import { tryExplain } from "../npm/index.js";

const form = document.querySelector("#cron-form");
const input = document.querySelector("#cron-expression");
const fields = [...document.querySelectorAll("[data-field]")];
const presets = [...document.querySelectorAll("[data-expression]")];
const result = document.querySelector("#play-result");
const label = document.querySelector("#result-label");
const description = document.querySelector("#result-description");
const detail = document.querySelector("#result-detail");
const copyButton = document.querySelector('[data-copy="result-output"]');
let pendingUpdate;

function explainExpression() {
  clearTimeout(pendingUpdate);
  const expression = input.value.trim();
  const parts = expression ? expression.split(/\s+/) : [];
  const explanation = tryExplain(expression);

  for (const [index, field] of fields.entries()) {
    field.textContent = parts.length === fields.length ? parts[index] : "—";
  }

  for (const preset of presets) {
    preset.setAttribute("aria-pressed", String(preset.dataset.expression === expression));
  }

  result.dataset.state = explanation.ok ? "valid" : "invalid";
  input.setAttribute("aria-invalid", String(!explanation.ok));
  label.textContent = explanation.ok ? "Valid expression" : "Check the expression";
  description.textContent = explanation.ok ? explanation.description : explanation.error.message;
  detail.hidden = explanation.ok;
  detail.textContent = explanation.ok ? "" : explanation.error.code;
}

form.addEventListener("submit", (event) => {
  event.preventDefault();
  explainExpression();
});

for (const preset of presets) {
  preset.addEventListener("click", () => {
    input.value = preset.dataset.expression;
    explainExpression();
  });
}

input.addEventListener("input", () => {
  clearTimeout(pendingUpdate);
  pendingUpdate = setTimeout(explainExpression, 220);
});

// Flush pending edits before the shared copy handler reads the result.
copyButton.addEventListener("click", explainExpression, { capture: true });
copyButton.hidden = false;

explainExpression();
