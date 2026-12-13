# Coding Standards

> Applies to all code in this repo, written by humans or LLMs. Where this document is silent, follow standard C# / .NET conventions (Microsoft's framework design guidelines and C# coding conventions). Rules that can be automated are codified in `.editorconfig`, `Directory.Build.props` (analyzers, warnings as errors) and `web/` ESLint/Prettier; the rest are enforced in review.

**The guiding principle: code is written to be read.** Optimize for the reader, not for fewer lines or fewer tokens. Longer, plainer code is preferred over compact, clever code.

## 1. Braces

Always use braces on `if`, `else`, `for`, `foreach`, `while`, `using` and `lock` blocks. No single-line `if`s and no brace-less bodies, even for a single statement.

```csharp
// Bad
if (run.IsFinished) return;
if (run.IsFinished)
    return;

// Good
if (run.IsFinished)
{
    return;
}
```

Expression-bodied members and `switch` expressions are fine when they are genuinely simple (see §3).

## 2. Lambdas

Simple lambdas are fine, with or without braces:

```csharp
var active = apps.Where(app => app.Enabled);
```

If a lambda needs more than one simple expression, or you are nesting calls inside it, **write a named method instead**. A named method gives the logic a name, a debugger frame, and a place for a test.

```csharp
// Bad
var names = runs.Where(r => r.Apps.Any(a => a.Status == AppRunStatus.Failed && a.Finished > cutoff)).Select(r => r.Apps.First(a => a.Status == AppRunStatus.Failed).Name);

// Good
var names = runs
    .Where(run => HasRecentFailure(run, cutoff))
    .Select(FirstFailedAppName);
```

## 3. No cramming

- One statement per line.
- Don't nest calls to squeeze a computation into one line. Introduce a well-named local variable for each meaningful step.
- Don't use ternaries inside ternaries, or ternaries as call arguments, when an `if` or a local would read better.
- Don't combine unrelated work into one expression just because it is possible.

### Ternaries and pattern matching

Simple, single-level uses are fine and encouraged where they read naturally: `x is null`, `x is not null`, `x is Foo foo`, and a flat ternary such as `var version = attribute is null ? "unknown" : attribute.InformationalVersion;`.

**Nested ternaries and excessive pattern matching should be avoided.** This is not a ban, but using them needs a good reason (for example a flat `switch` expression over an enum that is clearer than the equivalent `if` chain). If you reach for one, ask whether an `if`/`else`, a `switch` statement or a named method would be easier to read.

Warning signs of "excessive":

- A ternary in either branch of another ternary.
- Property patterns, relational patterns or `and`/`or` combinators stacked in one `is` expression, or nested property patterns (`x is { A: { B: > 0 } }`).
- A `switch` expression whose arms contain their own patterns, ternaries or multi-step logic.
- A pattern you have to read twice to understand.

```csharp
// Bad
var label = run.IsFinished ? (run.Failed ? "failed" : "done") : (run.IsQueued ? "queued" : "running");
if (app is { Config: { Patches: { Count: > 0 } } } and not { Enabled: false })
{
    ...
}

// Good
var label = DescribeStatus(run);

if (app.Enabled && app.Config.Patches.Count > 0)
{
    ...
}
```

```csharp
// Bad
return Results.Ok(Map(await repo.FindAsync(Parse(id), ct) ?? throw new NotFoundException(id)));

// Good
var runId = RunId.Parse(id);
var run = await repo.FindAsync(runId, ct);

if (run is null)
{
    throw new NotFoundException(runId);
}

return run.ToDto();
```

## 4. Avoid chaining a property off a method call

Don't access a property or indexer directly on the result of a method call (including `(await x).Y`). Assign the result to a local first.

```csharp
// Bad
var name = (await repo.FindAsync(id, ct)).DisplayName;
var count = GetBundle(id).Patches.Count;

// Good
var app = await repo.FindAsync(id, ct);
var name = app.DisplayName;

var bundle = GetBundle(id);
var count = bundle.Patches.Count;
```

Fluent chains of *method* calls (LINQ, EF Core queries, builders) are fine, with one call per line as shown in §2. The problem this rule targets is the mixed `Method().Property` form, which hides where the method result is used.

## 5. Line breaks and length

- **No arbitrary column limit.** Don't wrap a line because it hit column 80/100/120, and don't leave the editor's wrapping to decide for you.
- Break lines where it makes the code clearer: one argument or parameter per line when a list is long or its elements are non-trivial, one chained call per line, aligned `?:` branches, and so on.
- Prefer a single line when the whole thing is short and clear.

```csharp
var job = new PatchJob(
    app.PackageName,
    apk.Path,
    bundleFile.Path,
    selection.Includes,
    selection.Options,
    keystore);
```

## 6. Whitespace and blocks

Use blank lines to separate logical blocks inside a method: guard clauses, setup, the main work, and the return each get breathing room. Don't pack a method into an unbroken wall of statements, and don't add blank lines between every line either.

```csharp
public async Task<RunId> StartAsync(StartRun command, CancellationToken ct)
{
    var app = await apps.FindAsync(command.AppId, ct);

    if (app is null)
    {
        throw new NotFoundException(command.AppId);
    }

    var snapshot = app.ToConfigSnapshot();
    var run = Run.Queue(snapshot, clock.GetUtcNow());

    await runs.AddAsync(run, ct);
    queue.Signal(run.Id);

    return run.Id;
}
```

## 7. Comments

- Use inline comments **only when they add clarity** that the code can't: *why* something is done, a non-obvious constraint, a workaround with a link or reason, a spec reference.
- Don't narrate what the code already says (`// increment counter`). If a comment is needed to explain *what* a block does, extract it into a well-named method instead.
- XML doc comments (`///`) on public API of ports and other types that cross project boundaries are welcome; they should say something the name doesn't.
- No commented-out code.

## 8. Naming and structure

- Standard .NET naming: `PascalCase` types/members, `camelCase` locals/parameters, `_camelCase` private fields (or primary-constructor parameters), `I`-prefixed interfaces, `Async` suffix on `Task`-returning methods.
- Names should be descriptive; no abbreviations beyond well-known ones (`Id`, `Url`, `Ssh`).
- One top-level type per file; file name matches the type.
- Prefer small methods and small classes with a single responsibility. If a method needs section comments, it wants to be several methods.
- Use file-scoped namespaces. Keep `using`s sorted, `System` first, unused ones removed.

## 9. Language features

- `Nullable` is enabled everywhere; don't suppress with `!` unless the reason is obvious or commented.
- Prefer immutable `record`s / `readonly record struct` for domain values and DTOs.
- Primary constructors are fine for dependency injection (`public sealed class RunsController(IRunService runs)`).
- `var` when the type is obvious from the right-hand side or irrelevant to the reader; otherwise write the type.
- Pass a `CancellationToken` through every async call chain; never `async void`; never block on async (`.Result`, `.Wait()`).
- Don't use `dynamic`, reflection tricks, or clever operator overloading where plain code works.

## 10. Architecture rules (summary; details in [DESIGN.md](DESIGN.md) §5, §14.1)

- Layers are separate projects: `DevHangar.Core` ← `DevHangar.Data` ← `DevHangar.Api`. `Core` references neither of the others. Don't add a project reference that points the wrong way.
- Depend on ports (interfaces), not concrete adapters; constructors take interfaces. External tools are always behind a port: the git CLI, the devcontainer CLI, Docker (Docker.DotNet), processes and the filesystem. Only `Program.cs` and the `AddXxx()` extension methods know concrete classes.
- Endpoints are thin: validate, map, call a `Core` service, map the result. No business logic in endpoint handlers or SignalR hubs.
- Time comes from `TimeProvider`, never `DateTime.Now` / `UtcNow`.
- Type mapping uses extension methods owned by the destination type (e.g. `workspace.ToDto()` lives with the DTO).

## 11. Tests

- Test names describe behavior: `Stop_WhenRunIsQueued_MarksRunCancelled`.
- Arrange / Act / Assert separated by blank lines (no `// Arrange` comments needed).
- Prefer hand-written fakes over mocking libraries; use contract test base classes for ports so fakes and real adapters are held to the same behaviour.
- No sleeping or real clocks in tests; use `FakeTimeProvider`.
- Tests follow the same readability rules as production code.

## 12. Frontend (TypeScript / Svelte)

The same readability principles apply: braces always, no crammed one-liners, named functions over complex inline callbacks, comments only where they add clarity. Use the ESLint/Prettier config in `web/` for formatting details; Prettier's `printWidth` should be set high (or off) to honor the "no arbitrary line limit" rule.

## Enforcement

- `.editorconfig`: `csharp_prefer_braces = true:error`, file-scoped namespaces, naming rules. `Directory.Build.props` turns on `AnalysisMode=All`, `EnforceCodeStyleInBuild` and `TreatWarningsAsErrors`, so violations fail the build.
- `dotnet format --verify-no-changes` and `npm run lint` (Prettier + ESLint with `curly: all`) in CI.
- Analyzers where available for the rest (e.g. IDE0011 braces; custom Roslyn analyzers only if a rule matters enough to justify it, such as "no property access on a method-call result").
- Rules that can't be automated stay in this document and in code review.
