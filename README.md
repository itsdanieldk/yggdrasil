# 🌲 Yggdrasil

**Static Site Generator for itsdaniel.dk, Written in F#**

[![itsdaniel.dk](https://img.shields.io/badge/site-itsdaniel.dk-000000.svg)](https://itsdaniel.dk)
[![CI](https://github.com/itsdanieldk/yggdrasil/actions/workflows/ci.yml/badge.svg)](https://github.com/itsdanieldk/yggdrasil/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4.svg?logo=dotnet)

Yggdrasil turns the Markdown and YAML in [`content/`](content) and the files in [`static/`](static) into a
portable `dist/` — pages, feeds, share cards, CSS and JS — with nothing running at request time. Any static host
works; this one deploys to Vercel.

- **Fail-loud validation** — every content error is listed at once, before anything is written
- **No Node toolchain** — standalone Tailwind and esbuild binaries, checksum-verified and cached in `.bin/`
- **OG share cards** — 1200×630 PNGs drawn with SkiaSharp at build time
- **Reference-checked output** — the build fails if any emitted `href`, `src` or `srcset` doesn't resolve

> **Personal project.** It builds one site, [itsdaniel.dk](https://itsdaniel.dk). The generator is MIT; the content
> isn't (see [License](#license)).

## Install

```sh
git clone https://github.com/itsdanieldk/yggdrasil.git
```

Needs the .NET 11 SDK, pinned in `global.json`. The first build downloads **Tailwind 4.3.3** and **esbuild 0.28.1**
into `.bin/` and rejects any download that doesn't match its checksum in
[`Assets.fs`](src/Yggdrasil.Generate/Assets.fs). Platforms are Tailwind's: macOS, Linux (glibc or musl) and Windows, on
x64 or arm64.

## Quick start

```sh
dotnet run --project src/Yggdrasil.Generate    # build the site into dist/
bash scripts/check-dist.sh                     # the output checks CI runs
python3 -m http.server 8799 --directory dist   # preview it
```

A run validates all content, recreates `dist/`, copies `static/`, builds minified CSS and JS, draws the share cards,
renders every route in parallel and checks every reference. It finds the project root through `global.json`, so it
works from any directory.

## Content

| Collection | File                                  | Required                         | Optional                                     |
| ---------- | ------------------------------------- | -------------------------------- | -------------------------------------------- |
| Notes      | `content/notes/<slug>/index.md`       | `title`, `description`, `date`   | `updatedDate`, `tags`, `draft`, `featured`   |
| Projects   | `content/projects/<slug>/index.md`    | as notes                         | as notes, plus `demoURL`, `repoURL`          |
| Pages      | `content/pages/{home,about}/index.md` | `title`, `description`           | `heading`, `emoji`                           |
| Fragrances | `content/fragrances/<slug>.yaml`      | `name`, `house`, `url`, `rating` | `note`, `concentration`, `wishlist`, `draft` |

- **The folder or file name is the slug, and so the URL**: lowercase letters, digits and single hyphens. Anything the
  loader would otherwise skip (a stray file, an `Index.md`, a `.yml` fragrance) fails the build instead.
- **Unknown keys fail the build**, and each collection accepts only its own. Dates are ISO (`2026-09-29`);
  `draft: true` leaves an entry out, `featured: true` lists it first, and a `wishlist: true` fragrance takes no
  `rating`.
- **Images**: put the PNG next to `index.md` and link it as `![alt](./name.png)`. The page points at
  `/images/<collection>/<slug>/name.webp`, which nothing generates, so convert it into `static/images/` yourself. A
  fragrance's photos are `static/images/fragrances/<slug>/bottle.png` and `bottle@2x.png`.
- **Code fences need a supported language**: `fsharp`/`fs`/`f#`, `scala` or `bash`/`shell`/`sh`/`shellscript`; leave a
  fence untagged for a plain block. To add a language, see [`assets/grammars/README.md`](assets/grammars/README.md).

## Making it yours

- **Identity is data:** `site.yaml` (name, author, tagline, URL, avatar, socials, nav and each index page's title and
  description), the home and about pages, and the avatar and favicons in `static/`. The home page's description also
  feeds RSS, the web manifest and the structured data.
- **The theme is code:** layout, components, colors and routes in `src/Yggdrasil.Web`, including the intro lines and
  the wishlist heading in `Views/`, the manifest's categories (`Feed.fs`), the page language (`Layouts.fs`,
  `JsonLd.fs`) and the avatar's 800×800 size (`JsonLd.fs`).
- **Share cards draw from the Latin-subset TTFs in `assets/fonts/`**, so a title or tag with another character (`→`,
  `λ`) fails the build rather than drawing an empty box.
- The footer year is fixed at build time; rebuild to refresh it.
- `content/fragrances/` is a personal collection you'll want to delete.

## Environment

| Variable      | Default                 | Purpose                                                                             |
| ------------- | ----------------------- | ----------------------------------------------------------------------------------- |
| `SITE_URL`    | `site.yaml`'s `url`     | Absolute `http(s)` base URL for canonical links, Open Graph and feeds               |
| `SITE_ROOT`   | found via `global.json` | Project root (a CLI argument wins); must hold `global.json` and `site.yaml`         |
| `SKIP_ASSETS` | _(unset)_               | Any value skips CSS/JS, share cards and reference checks: for HTML iteration only   |

`SITE_ROOT` is checked because the build deletes `dist/` beneath it.

## Deploying

Vercel's build image has no .NET, so CI builds the site and uploads it prebuilt. The `deploy` job in
[`ci.yml`](.github/workflows/ci.yml) runs once `test` and `generate` pass on `main`, stages the deployment with
`--skip-domain`, smoke-tests it and only then promotes it. Git deployments are off in `vercel.json`, so CI is the only
path to production; to roll back, promote the previous deployment in the Vercel dashboard and revert the commit.

It needs the repository secrets `VERCEL_TOKEN`, `VERCEL_ORG_ID` and `VERCEL_PROJECT_ID` (the last two from
`.vercel/project.json` after `vercel link`), and `VERCEL_AUTOMATION_BYPASS_SECRET` (**Settings → Deployment
Protection → Protection Bypass for Automation**) to get the smoke test past SSO. Set `SITE_URL` in the Vercel
environment if it differs from `site.yaml`'s `url`.

- **Don't hand-write `.vercel/output/config.json`:** `vercel build` derives the CSP and HSTS headers from
  `vercel.json`, and by hand they silently go missing.
- **Don't turn on `cleanUrls`:** Vercel then never maps `/` or `/about` to a page, so every page 404s.
- **Vercel Web Analytics can't work here:** its routes exist only on deployments Vercel builds itself.

## Projects

| Project                  | Description                                                                    |
| ------------------------ | ------------------------------------------------------------------------------ |
| `src/Yggdrasil.Content`  | Domain model and content pipeline: parsing, validation, Markdown, highlighting |
| `src/Yggdrasil.Web`      | Views, layouts, feeds and routes                                               |
| `src/Yggdrasil.Generate` | The entry point: assets, share cards, writing and checking `dist/`             |
| `tests/Yggdrasil.Tests`  | Expecto suite, run with `dotnet test`                                          |

Around them: `content/` (Markdown, YAML and source PNGs), `static/` (copied verbatim), `assets/` (Tailwind and esbuild
inputs, grammars, share-card fonts) and `scripts/check-dist.sh` (the output checks, shared with CI). `dist/` and
`.bin/` are build output and gitignored.

## License

The generator (`src/`, `tests/`, `assets/`, build config and docs) is [MIT](LICENSE.md): take it and build your own
site. The content is not. Notes, project write-ups, fragrance reviews and the avatar are reserved
([`LICENSE-CONTENT.md`](LICENSE-CONTENT.md) has the exact paths), and the fragrance photographs under
`static/images/fragrances/` are third-party product shots that a fork should delete. Redistributed third-party files
carry attribution beside themselves: [`assets/grammars/README.md`](assets/grammars/README.md) for the grammars and
theme, and `static/fonts/OFL.txt` for the fonts (served at `/fonts/OFL.txt`, as the SIL OFL requires).
