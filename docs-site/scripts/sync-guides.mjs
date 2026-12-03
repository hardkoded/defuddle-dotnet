import { readFile, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const docsSite = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const repoRoot = path.resolve(docsSite, "..");
const contentDir = path.join(docsSite, "src/content/docs");
const repo = "https://github.com/hardkoded/defuddle-dotnet";

const pages = [
    {
        source: "docs/articles/quickstart.md",
        output: "quickstart.md",
        title: "Quickstart",
        label: "Quickstart",
        target: "/quickstart/",
    },
    {
        source: "docs/articles/options.md",
        output: "options.md",
        title: "Options",
        label: "Options",
        target: "/options/",
    },
    {
        source: "docs/articles/response.md",
        output: "response.md",
        title: "Response and metadata",
        label: "Response and metadata",
        target: "/response/",
    },
    {
        source: "docs/articles/markdown.md",
        output: "markdown.md",
        title: "Markdown",
        label: "Markdown",
        target: "/markdown/",
    },
    {
        source: "docs/articles/extractors.md",
        output: "extractors.md",
        title: "Site extractors",
        label: "Site extractors",
        target: "/extractors/",
    },
    {
        source: "docs/articles/debugging.md",
        output: "debugging.md",
        title: "Debugging",
        label: "Debugging",
        target: "/debugging/",
    },
    {
        source: "docs/articles/cli.md",
        output: "cli.md",
        title: "CLI",
        label: "CLI",
        target: "/cli/",
    },
    {
        source: "docs/articles/migrating.md",
        output: "migrating.md",
        title: "Migrating from upstream",
        label: "Migrating from upstream",
        target: "/migrating/",
    },
];

const pageTargets = new Map(pages.map((page) => [path.posix.basename(page.source), page.target]));

for (const page of pages) {
    const raw = await readFile(path.join(repoRoot, page.source), "utf8");
    const body = rewriteLinks(stripTitle(raw.replace(/^\uFEFF/, "")));
    const description = describe(body);
    const frontmatter = [
        "---",
        `title: ${JSON.stringify(page.title)}`,
        `description: ${JSON.stringify(description)}`,
        `editUrl: ${JSON.stringify(`${repo}/edit/main/${page.source}`)}`,
        "sidebar:",
        `  label: ${JSON.stringify(page.label)}`,
        "---",
        "",
    ].join("\n");
    await writeFile(path.join(contentDir, page.output), `${frontmatter}${body.trim()}\n`);
}

console.log(`Synced ${pages.length} guide pages into ${path.relative(repoRoot, contentDir)}`);

function stripTitle(markdown) {
    return markdown.replace(/^#\s+[^\n]*\n+/, "");
}

function describe(markdown) {
    const paragraph = markdown
        .split(/\n\s*\n/)
        .map((block) => block.trim())
        .find((block) => block && !block.startsWith("#") && !block.startsWith("```") && !block.startsWith("|") && !block.startsWith("<") && !block.startsWith("<!--"));
    const text = (paragraph ?? "Defuddle for .NET")
        .replace(/\[([^\]]+)\]\([^)]+\)/g, "$1")
        .replace(/[`*_]/g, "")
        .replace(/\s+/g, " ")
        .trim();
    return text.length > 160 ? `${text.slice(0, 157).trimEnd()}...` : text;
}

function rewriteLinks(markdown) {
    const withGuides = markdown.replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, (full, text, href) => {
        if (/^[a-z][a-z0-9+.-]*:/i.test(href) || href.startsWith("#") || href.startsWith("/")) return full;
        const hashAt = href.indexOf("#");
        const file = hashAt >= 0 ? href.slice(0, hashAt) : href;
        const hash = hashAt >= 0 ? href.slice(hashAt) : "";
        const target = pageTargets.get(path.posix.basename(file));
        if (!target) return full;
        return `[${text}](${target}${hash})`;
    });
    return withGuides.replace(
        /href=(['"])\/examples\//g,
        `href=$1${repo}/blob/main/examples/`,
    );
}
