namespace Yggdrasil.Web.Views

open Yggdrasil.Web
open Yggdrasil.Content

open Giraffe.ViewEngine

module Note =

    let index (config: SiteConfig) (byYear: (int * Note list) list) =
        let meta = config.Pages.Notes
        let body =
            Components.container [
                div [ _class "space-y-10" ] [
                    Components.pageHeading [ txt "Notes" ]
                    p [ _class "animate"; Components.stagger 1 ] [ txt "Thoughts on functional programming, software architecture, and lessons learned along the way." ]
                    div [ _class "space-y-4" ] [
                        for i, (year, notes) in List.indexed byYear do
                            section [ _class "animate space-y-4"; Components.stagger (i + 2) ] [
                                div [ _class "text-sm font-semibold uppercase tracking-wider text-black/40 dark:text-white/40" ] [ txt (string year) ]
                                div [] [ Components.cardList (notes |> List.map FeedEntry.Note) ]
                            ]
                    ]
                ]
            ]

        { Layouts.page config "/notes" meta.Title meta.Description [ body ] with
            ActivePath = Some "/notes" }

    let show (config: SiteConfig) (note: Note) (prev: Note option) (next: Note option) =
        let entry = FeedEntry.Note
        ArticleLayout.page config (entry note) (Option.map entry prev) (Option.map entry next) []
