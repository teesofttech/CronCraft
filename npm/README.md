# CronCraft for Node.js

Explain or validate common five-field Unix cron schedules in Node.js 22 or
later. The package uses ES modules and includes TypeScript declarations.

## Set up a project

Run these commands in an empty directory with Node.js 22 or later. The
`type` setting configures the project to use ES modules.

```sh
npm init -y
npm pkg set type=module
npm install @teesofttech/croncraft
```

## JavaScript example

Save this as `explain.mjs`.

```js
import { tryExplain, validate } from "@teesofttech/croncraft";

const result = tryExplain("*/15 * * * *");
if (result.ok) {
  console.log(result.description); // Every 15 minutes
} else {
  console.error(result.error.message);
}

const validation = validate("*/61 * * * *");
if (!validation.valid) {
  const { code, field, value, message } = validation.error;
  console.error({ code, field, value, message });
}
```

```sh
node explain.mjs
```

The deliberately invalid second expression reports `invalid_field_value`
for the `minute` field and points to `*/61` as the offending value.

## TypeScript example

Save this as `explain.ts` in the same project. CronCraft includes its own
types. Checking `valid` or `ok` lets TypeScript narrow the result to the
branch containing the error or description.

```ts
import { tryExplain, validate, type CronValidationError } from "@teesofttech/croncraft";

function reportError({ code, field, value, message }: CronValidationError): void {
  console.error({ code, field, value, message });
}

const validation = validate("0 0 9 ? * MON-FRI");
if (!validation.valid) {
  reportError(validation.error); // unsupported_syntax
}

const result = tryExplain("0 9 * JAN,MAR MON-FRI");
if (result.ok) {
  console.log(result.description);
} else {
  reportError(result.error);
}
```

Install the compiler, compile the example with strict checks, and run it.

```sh
npm install --save-dev typescript
npx tsc explain.ts --strict --module NodeNext --target ES2022 --outDir dist
node dist/explain.js
```

Both functions return a result object. Use `validate` when you only need to
check an expression and `tryExplain` when you want its English description.
Use the error `code` in application logic, `message` for display, and `field`
and `value` to highlight the input that needs attention.

## Schedules to try

| Expression | Result |
| --- | --- |
| `*/15 * * * *` | Every 15 minutes |
| `0 9 * * MON-FRI` | At 09:00 on weekdays |
| `0 9 1,15 * *` | At 09:00 on the first and fifteenth of each month |
| `0 9 * JAN,MAR MON-FRI` | At 09:00 on weekdays in January and March |
| `*/61 * * * *` | `invalid_field_value` in the minute field |
| `0 0 9 ? * MON-FRI` | `unsupported_syntax` for a Quartz expression |

## Supported syntax

| Area | npm package |
| --- | --- |
| Unix fields | Minute, hour, day of month, month, and day of week |
| Syntax | Wildcards, individual values, lists, ascending ranges, and steps on wildcards or ranges |
| Names | Case-insensitive `JAN`–`DEC` and `SUN`–`SAT`. Numeric Sunday can be `0` or `7`. |
| Day fields | Use a plain `*` in at least one day field |
| Output | English descriptions powered by [cRonstrue](https://github.com/bradymholt/cRonstrue) |
| Outside the current scope | Aliases, Quartz syntax, timezone conversion, additional locales, and English-to-cron |

Validation checks syntax and field bounds. The npm and .NET implementations
share selected test fixtures, and English phrasing can vary between them.
For Quartz schedules, localized descriptions, and timezone-aware previews,
see the [CronCraft .NET and CLI guides](https://teesofttech.github.io/CronCraft/docs/).
```

## Try a local build

From a checkout, create an npm tarball:

```sh
cd npm
npm ci
npm pack
```

From your consuming project, install the tarball using its actual path:

```sh
npm install /path/to/CronCraft/npm/teesofttech-croncraft-0.1.0.tgz
```
