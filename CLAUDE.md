# Porting an upstream change

This repository ports [defuddle](https://github.com/kepano/defuddle) to .NET (upstream 0.19.13, commit `aabdc31`). Follow [CONTRIBUTING.md](CONTRIBUTING.md), including its porting, test layout, examples, and publishing rules.

- Read the upstream source before you write C#. Keep file, class, and function names recognizable, and keep the `Maps to` notes in XML comments.
- Port every test that the upstream commit adds or changes, with the same name, steps, and assertions. A ported test checks everything its upstream test checks.
- Never edit a file in `tests/Defuddle.Tests/Expected` to match the port's output.
- Public types mirror upstream types. Do not use `object` or `dynamic` for a property that upstream types.
- Update `docs/articles/` when public API or behavior changes.

# Reviewing C# code

- **Upstream parity** wins over the points below. If upstream behaves the same way on purpose, report it instead of changing the port.
- **Compatibility.** `src/` must build for `netstandard2.0` and `net10.0`.
- **Cancellation.** Pass the caller's `CancellationToken` to every awaited call. A caller cancel surfaces as cancellation.
- **Cleanup.** Dispose every `HttpResponseMessage` and stream. Give every network wait a bound.
- **Security.** Page content is untrusted. Escape values interpolated into HTML and strip dangerous URLs, as upstream does.
- **Regex.** Give a regex that matches page text a match timeout. Use `\z`, not `$`, when a trailing newline must not match.
- **Culture.** Use `CultureInfo.InvariantCulture` for numbers and dates.

# Before you push

CSharpier owns formatting. Run `dotnet csharpier format .` from the repository root before every commit. `dotnet build Defuddle.slnx` and `dotnet test Defuddle.slnx` must pass.
