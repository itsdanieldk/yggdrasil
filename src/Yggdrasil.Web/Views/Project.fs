namespace Yggdrasil.Web.Views

open Yggdrasil.Web
open Yggdrasil.Content

open Giraffe.ViewEngine

module Project =

    let index (config: SiteConfig) (projects: Project list) =
        let meta = config.Pages.Projects

        let body =
            Components.container [
                div [ _class "space-y-10" ] [
                    Components.pageHeading [ txt "Projects" ]
                    p [ _class "animate"; Components.stagger 1 ] [ txt "Open source work and side projects, mostly in the F# and .NET ecosystem." ]
                    ul [ _class "animate flex flex-col gap-4"; Components.stagger 2 ] [
                        for project in projects -> li [] [ Components.arrowCard (FeedEntry.Project project) ]
                    ]
                ]
            ]

        { Layouts.page config "/projects" meta.Title meta.Description [ body ] with
            ActivePath = Some "/projects" }

    let show (config: SiteConfig) (project: Project) (prev: Project option) (next: Project option) =
        let links =
            [ project.DemoUrl |> Option.map (fun url -> "demo", url)
              project.RepoUrl |> Option.map (fun url -> "repository", url) ]
            |> List.choose id

        let linkNav =
            [ if not (List.isEmpty links) then
                  nav [ _class "animate flex gap-1" ] [
                      for i, (label, url) in List.indexed links do
                          if i > 0 then
                              span [] [ txt "/" ]

                          Components.siteLink { Components.link with External = true } url [ txt label ]
                  ] ]

        let entry = FeedEntry.Project
        ArticleLayout.page config (entry project) (Option.map entry prev) (Option.map entry next) linkNav
