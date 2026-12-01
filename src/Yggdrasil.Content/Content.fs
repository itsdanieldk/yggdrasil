namespace Yggdrasil.Content

type SiteContent =
    { Notes: Note list
      Projects: Project list
      Fragrances: Fragrance list
      Home: Page
      About: Page }

type ContentPaths =
    { ContentRoot: string
      GrammarRoot: string }

module Content =

    let ownedFragrances (fragrances: Fragrance list) =
        fragrances
        |> List.filter (fun f -> not f.Wishlist)
        |> List.sortBy (fun f -> -(defaultArg f.Rating 0.0), f.Name)

    let wishlistFragrances (fragrances: Fragrance list) =
        fragrances
        |> List.filter (fun f -> f.Wishlist)
        |> List.sortBy (fun f -> f.House, f.Name)

    let tagCounts (notes: Note list) (projects: Project list) =
        let noteTags = notes |> List.collect (fun n -> n.Tags)
        let projectTags = projects |> List.collect (fun p -> p.Article.Tags)

        noteTags @ projectTags
        |> List.countBy id
        |> List.sortBy (fun (tag, count) -> -count, tag)

    let notesByYear (notes: Note list) =
        notes
        |> List.groupBy (fun n -> n.Date.Year)
        |> List.sortByDescending fst

    let allTags (content: SiteContent) =
        tagCounts content.Notes content.Projects |> List.map fst

    let tagSlugErrors (tags: string list) =
        tags
        |> List.groupBy Util.slugifyTag
        |> List.collect (fun (slug, group) ->
            let names = group |> List.map (fun t -> $"\"{t}\"") |> String.concat ", "
            [ if slug = "" then
                  $"tag {names} has no URL-safe characters, so it has no page of its own — rename it"
              elif List.length group > 1 then
                  $"tags {names} all slugify to \"{slug}\" — rename one so each tag has its own page" ])

    let private hasTag (tag: string) (article: Article) =
        List.contains tag article.Tags

    let notesWithTag (tag: string) (content: SiteContent) =
        content.Notes |> List.filter (hasTag tag)

    let projectsWithTag (tag: string) (content: SiteContent) =
        content.Projects |> List.filter (fun p -> hasTag tag p.Article)

    // Lists are newest first, so the previous item is the next one along.
    let withNeighbours (items: 'a list) =
        let arr = List.toArray items

        arr
        |> Array.mapi (fun i item -> item, Array.tryItem (i + 1) arr, Array.tryItem (i - 1) arr)
        |> List.ofArray

    let feedEntries content =
        (content.Notes |> List.map FeedEntry.Note)
        @
        (content.Projects |> List.map FeedEntry.Project)
        |> List.sortByDescending (fun e -> e.Article.Date)
