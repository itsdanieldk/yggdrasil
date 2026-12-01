namespace Yggdrasil.Web

open Yggdrasil.Content

open Giraffe.ViewEngine

module ArticleLayout =

    let private body (entry: FeedEntry) (prev: FeedEntry option) (next: FeedEntry option) (extra: XmlNode list) =
        let post = entry.Article
        let section = $"/{entry.Collection}"

        [ Components.readingProgress
          Components.container [
              div [ _class "animate" ] [ Components.backToPrev section [ txt $"Back to {entry.Collection}" ] ]
              div [ _class "space-y-1 my-10" ] [
                  div [ _class "animate flex items-center gap-1.5"; Components.stagger 1 ] [
                      div [ _class "font-base text-sm" ] [ Components.formattedDate post.Date ]
                      rawText "&bull;"
                      div [ _class "font-base text-sm" ] [ txt post.ReadingTime ]
                      match post.UpdatedDate with
                      | Some ud when ud <> post.Date ->
                          div [ _class "contents" ] [
                              rawText "&bull;"
                              div [ _class "font-base text-sm" ] [ txt "Updated: "; Components.formattedDate ud ]
                          ]
                      | _ -> ()
                  ]
                  div [ _class "animate flex items-center gap-2"; Components.stagger 2 ] [
                      h1 [ _class "text-3xl font-semibold tracking-tight text-black dark:text-white" ] [ txt post.Title ]
                      Components.copyLinkButton
                  ]
                  if not (List.isEmpty post.Tags) then
                      div [ _class "animate flex flex-wrap gap-1.5"; Components.stagger 3 ] [
                          for tag in post.Tags -> Components.tagPill tag (Components.tagPath tag)
                      ]
                  yield! extra
              ]
              article [ _class "animate"; Components.stagger 4 ] [ rawText post.Body ]
              yield! Components.postNavigation prev next
          ] ]

    // A note or project page: the article, with `extra` under its tags, and the head metadata and JSON-LD
    // that go with it.
    let page
        (config: SiteConfig)
        (entry: FeedEntry)
        (prev: FeedEntry option)
        (next: FeedEntry option)
        (extra: XmlNode list)
        =
        let post = entry.Article

        { Layouts.page config entry.Path post.Title post.Description (body entry prev next extra) with
            OgType = "article"
            OgImage = Some(Site.ogImagePath entry.Collection post.Id)
            JsonLd = Some(JsonLd.article config entry)
            ActivePath = Some $"/{entry.Collection}"
            Article =
                Some
                    { Published = post.Date
                      Modified = post.LastModified
                      Tags = post.Tags } }
