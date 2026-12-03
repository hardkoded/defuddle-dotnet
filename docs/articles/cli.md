# CLI

The `Defuddle.Cli` package is a .NET tool with the `defuddle` command. It follows the `parse` command of upstream's CLI.

## Install

```bash
dotnet tool install -g Defuddle.Cli
```

## Parse

The source is a file path, a URL, or HTML on standard input.

```bash
# Parse a local HTML file
defuddle parse page.html

# Parse a URL
defuddle parse https://example.com/article

# Parse HTML from stdin as Markdown
curl -L https://stephango.com/saw | defuddle parse --markdown

# Output as JSON with metadata
defuddle parse page.html --json

# Extract a specific property
defuddle parse page.html --property title

# Save the output to a file
defuddle parse page.html --markdown --output article.md
```

When there is no source argument, `defuddle parse` reads HTML from standard input. You can also pass `-`.

## Options

| Option | Alias | Description |
| --- | --- | --- |
| `--output <file>` | `-o` | Write the output to a file instead of standard output. |
| `--markdown` | `-m` | Convert the content to Markdown. |
| `--md` | | Alias for `--markdown`. |
| `--json` | `-j` | Output JSON with metadata and content. |
| `--frontmatter` | `-f` | Prepend YAML frontmatter, such as title, author, and source, to the output. |
| `--property <name>` | `-p` | Print one property, such as `title`, `description`, or `domain`. |
| `--debug` | | Enable debug mode. |
| `--lang <code>` | `-l` | Preferred language (BCP 47, such as `en`, `fr`, or `ja`). |
| `--user-agent <string>` | `-u` | Custom `User-Agent` header for HTTP requests. It helps with sites that reject the default. |
