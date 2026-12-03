// @ts-check
import { defineConfig } from "astro/config";
import starlight from "@astrojs/starlight";
import { satteri } from "@astrojs/markdown-satteri";
import { baseLinksPlugin } from "./src/base-links.mjs";
import { siteBase, siteOrigin } from "./site.mjs";
import apiSidebar from "./src/generated/api-sidebar.json";

// https://astro.build/config
export default defineConfig({
    site: siteOrigin,
    base: siteBase,
    trailingSlash: "always",
    markdown: {
        processor: satteri({
            mdastPlugins: [baseLinksPlugin()],
        }),
    },
    integrations: [
        starlight({
            title: "Defuddle for .NET",
            description:
                "Get the main content of any page as clean HTML or Markdown. Unofficial community .NET port of defuddle.",
            logo: {
                src: "./src/assets/logo.png",
                alt: "Hardkoded",
            },
            favicon: "/favicon.png",
            customCss: [
                "@fontsource/inter/400.css",
                "@fontsource/inter/500.css",
                "@fontsource/inter/600.css",
                "@fontsource/inter/700.css",
                "@fontsource/dm-mono/400.css",
                "./src/styles/custom.css",
            ],
            expressiveCode: {
                themes: ["github-light", "github-dark"],
                useStarlightDarkModeSwitch: true,
                useStarlightUiThemeColors: true,
            },
            social: [
                { icon: "github", label: "GitHub", href: "https://github.com/hardkoded/defuddle-dotnet" },
            ],
            editLink: {
                baseUrl: "https://github.com/hardkoded/defuddle-dotnet/edit/main/docs-site/src/content/docs/",
            },
            credits: false,
            components: {
                Footer: "./src/components/Footer.astro",
                Head: "./src/components/Head.astro",
            },
            sidebar: [
                { label: "Docs", slug: "docs" },
                {
                    label: "Guides",
                    items: [
                        { label: "Quickstart", slug: "quickstart" },
                        { label: "Options", slug: "options" },
                        { label: "Response and metadata", slug: "response" },
                        { label: "Markdown", slug: "markdown" },
                        { label: "Site extractors", slug: "extractors" },
                        { label: "Debugging", slug: "debugging" },
                        { label: "CLI", slug: "cli" },
                        { label: "Migrating from upstream", slug: "migrating" },
                    ],
                },
                {
                    label: "Releases",
                    items: [
                        { label: "Overview", slug: "releases" },
                        { label: "v0.1.0", slug: "releases/v0-1-0" },
                    ],
                },
                {
                    label: "API",
                    collapsed: true,
                    items: apiSidebar,
                },
            ],
        }),
    ],
});
