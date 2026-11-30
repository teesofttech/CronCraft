# CronCraft for Node.js

Explain or validate common five-field Unix cron schedules in Node.js 22 or
later. The package uses ES modules and includes TypeScript declarations.

## Install

```sh
npm install @teesofttech/croncraft
```

## Usage

```js
import { tryExplain, validate } from "@teesofttech/croncraft";

const result = tryExplain("*/5 * * * *");
if (result.ok) console.log(result.description); // Every 5 minutes
else console.error(result.error.message);

const invalid = validate("*/61 * * * *");
if (!invalid.valid) console.error(invalid.error.code); // invalid_field_value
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

## Supported syntax

| Area | First release |
| --- | --- |
| Unix fields | Minute, hour, day of month, month, and day of week |
| Syntax | Wildcards, individual values, lists, ascending ranges, and steps on wildcards or ranges |
| Names | Case-insensitive `JAN`–`DEC` and `SUN`–`SAT`; numeric Sunday can be `0` or `7` |
| Day fields | Use a plain `*` in at least one day field |
| Output | English descriptions powered by [cRonstrue](https://github.com/bradymholt/cRonstrue) |
| Outside the current scope | Aliases, Quartz syntax, timezone conversion, additional locales, and English-to-cron |

The npm and .NET implementations share selected test fixtures. English phrasing
can vary between them. Validation checks syntax and field bounds.
