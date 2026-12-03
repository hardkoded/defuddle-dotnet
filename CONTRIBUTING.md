# Contributing

This is an unofficial community port of [defuddle](https://github.com/kepano/defuddle) to .NET. It currently ports upstream 0.19.13 (commit `aabdc31`). When the ported upstream commit moves, update that line here, in `README.md`, and in `CLAUDE.md` in the same change.

Every C# file starts with this header:

```
// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT
```

## JavaScript to C#

The full table is in [docs/articles/migrating.md](docs/articles/migrating.md). In short: `camelCase` options become PascalCase properties, `parseAsync` becomes `ParseAsync` and takes a `CancellationToken`, `fetch` becomes `HttpClient`, and the DOM is AngleSharp.

`src/` builds for `net10.0` and `netstandard2.0`. Use a polyfill from `src/Polyfill` when a newer API is missing on `netstandard2.0`.
The tests run on `net10.0`, and on `net472` (which uses the `netstandard2.0` build) on Windows. On another OS, pass `-p:TestNetFramework=true` to add `net472`; it needs Mono to run. CI runs the `net472` tests in the `test-netstandard2-0` job.

## Build and test

```shell
dotnet build Defuddle.slnx
dotnet test Defuddle.slnx
```

Warnings are errors.

## Formatting

[CSharpier](https://csharpier.com) owns formatting. Run `dotnet tool restore` once, then `dotnet csharpier format .` before you commit. Do not run `dotnet format whitespace` or a plain `dotnet format`, because that whitespace pass fights CSharpier. A [Husky.Net](https://github.com/alirezanet/Husky.Net) pre-push hook runs `dotnet csharpier check .` and blocks unformatted pushes. Building `src/Defuddle` installs the hook, except in CI (`CI=true`) or when `HUSKY=0` is set.

## Porting an upstream change

- Port every test that the upstream commit adds or changes. Keep its name, steps, and assertions.
- Copy upstream's fixtures (`tests/fixtures`) and expected output (`tests/expected`) unchanged into `tests/Defuddle.Tests/Fixtures` and `tests/Defuddle.Tests/Expected`. Do not edit an expected file to match what the port produces.
- Lay out ported tests like upstream:
  - Each upstream test file is a directory, named in PascalCase. `reddit-feed.test.ts` becomes `RedditFeed/`.
  - Each `describe` in that file is one test class file inside the directory.
  - Each `it` or `test` is one test method, named after its text.
  - Tests outside any `describe` go in `<Directory>/<Directory>Tests.cs`.
  - The namespace follows the directory.
- When the change adds or changes public API or user-visible behavior, update `docs/articles/` in the same pull request, using the C# names.
- Name anything you leave out in the pull request, with the reason, and open an issue for it.

## Examples

Every C# code block in `README.md` and `docs/articles` comes from a project in `examples/`. Do not type C# into those files by hand. [MarkdownSnippets.MsBuild](https://github.com/SimonCropp/MarkdownSnippets) rewrites the markdown when `examples/Quickstart` builds, so the code cannot drift from the API. Commit the markdown it rewrites. `examples/ArticleDocs` holds the snippets that only need to compile.

To add an example:

1. Create `examples/<Name>/<Name>.csproj` with `Microsoft.NET.Sdk` and a `Description`. `examples/Directory.Build.props` makes it a `net10.0` console app that references `Defuddle`.
2. Write `Program.cs` with the C# file header.
3. Put the code to show between `#region name` and `#endregion`. Region names must be unique across the repository.
4. Add the project to `Defuddle.slnx`.
5. Reference the snippet in a markdown file with `<!-- snippet: name -->` and `<!-- endSnippet -->`.
6. Run `dotnet build Defuddle.slnx` and check that `dotnet run --project examples/<Name>` works.

## Documentation site

The published site is Astro Starlight in `docs-site/`. It copies `docs/articles/` when it builds, and the API reference is generated with `npm run api`. See [docs-site/README.md](docs-site/README.md).

## Publishing

Versions come from git tags ([MinVer](https://github.com/adamralph/minver), prefix `v`). To publish, push a `v*` tag such as `v0.1.0` on `main`. The publish workflow tests, packs, and pushes the packages to NuGet. Add release notes under `docs-site/src/content/docs/releases/`, list the page in that folder's `index.mdx` and in the sidebar in `docs-site/astro.config.mjs`.
