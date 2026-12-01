module Yggdrasil.Tests.Support

open Yggdrasil.Content

open System
open System.IO

open Giraffe.ViewEngine

let projectRoot =
    match Yggdrasil.Generate.Config.tryFindProjectRoot () with
    | Some root -> root
    | None -> failwith "could not locate the project root (global.json) above the test assembly"

let contentPaths =
    { ContentRoot = Path.Combine(projectRoot, "content")
      GrammarRoot = Path.Combine(projectRoot, "assets", "grammars") }

let config =
    match Site.load (Path.Combine(projectRoot, "site.yaml")) with
    | Ok c -> c
    | Error errs -> failwithf "site config failed:\n%s" (String.concat "\n" errs)

let content =
    match SiteContent.load contentPaths with
    | Ok content -> content
    | Error errs -> failwithf "content load failed:\n%s" (String.concat "\n" errs)

let highlighter = Highlight.create contentPaths.GrammarRoot

// A fresh directory holding `files` (relative path, contents) for f to work in, deleted afterwards.
let withTempDir (files: (string * string) list) (f: string -> 'a) =
    let root = Path.Combine(Path.GetTempPath(), $"yggdrasil-test-{Guid.NewGuid():N}")
    Directory.CreateDirectory root |> ignore

    try
        for relative, contents in files do
            let path = Path.Combine(root, relative)
            Directory.CreateDirectory(Path.GetDirectoryName path) |> ignore
            File.WriteAllText(path, contents)

        f root
    finally
        if Directory.Exists root then
            Directory.Delete(root, true)

let renderNode (node: XmlNode) =
    RenderView.AsString.htmlNode node

open Yggdrasil.Web

let routeIn (source: SiteContent) (predicate: Route -> bool) =
    Route.all source |> List.find predicate

let noteRoute (id: string) =
    routeIn content (function
        | NoteShow(n, _, _) -> n.Id = id
        | _ -> false)

let projectRoute (id: string) =
    routeIn content (function
        | ProjectShow(p, _, _) -> p.Article.Id = id
        | _ -> false)

let tagRoute (tag: string) =
    routeIn content (function
        | TagShow(t, _, _) -> t = tag
        | _ -> false)

let hasNoteRoute (source: SiteContent) (id: string) =
    Route.all source
    |> List.exists (function
        | NoteShow(n, _, _) -> n.Id = id
        | _ -> false)
