namespace Yggdrasil.Content

open System
open System.IO

open YamlDotNet.Serialization
open YamlDotNet.Serialization.NamingConventions

type Social = { Name: string; Href: string }

type NavItem = { Label: string; Href: string }

type PageMeta = { Title: string; Description: string }

type Avatar = { Path: string; Alt: string }

type Person =
    { WorksFor: string option
      AlumniOf: string option
      KnowsAbout: string list }

// Only the generated index pages: home and about are content pages, described by their own frontmatter.
type IndexPages =
    { Notes: PageMeta
      Projects: PageMeta
      Fragrances: PageMeta
      Tags: PageMeta }

type SiteConfig =
    { BaseUrl: string
      Name: string
      Author: string
      Tagline: string
      Email: string
      Avatar: Avatar
      Person: Person
      Nav: NavItem list
      Socials: Social list
      NotesOnHomepage: int
      ProjectsOnHomepage: int
      OgDefaultTags: string list
      Pages: IndexPages }

module Site =

    [<CLIMutable>]
    type SocialDto = { Name: string; Href: string }

    [<CLIMutable>]
    type NavItemDto = { Label: string; Href: string }

    [<CLIMutable>]
    type AvatarDto = { Path: string; Alt: string }

    [<CLIMutable>]
    type PageMetaDto = { Title: string; Description: string }

    [<CLIMutable>]
    type PersonDto =
        { WorksFor: string
          AlumniOf: string
          KnowsAbout: string[] }

    [<CLIMutable>]
    type HomepageDto =
        { Notes: Nullable<int>
          Projects: Nullable<int> }

    [<CLIMutable>]
    type IndexPagesDto =
        { Notes: PageMetaDto
          Projects: PageMetaDto
          Fragrances: PageMetaDto
          Tags: PageMetaDto }

    [<CLIMutable>]
    type SiteDto =
        { Name: string
          Author: string
          Tagline: string
          Email: string
          Url: string
          Avatar: AvatarDto
          Person: PersonDto
          Nav: NavItemDto[]
          Socials: SocialDto[]
          OgDefaultTags: string[]
          Homepage: HomepageDto
          Pages: IndexPagesDto }

    // Unknown keys are skipped here and rejected by Yaml.rejectUnknownKeysOf, which reports every one.
    let private deserializer =
        DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build()

    // Errors name site.yaml whatever the path, so they read the same for every checkout.
    let private file = "site.yaml"

    // A missing section is one error, rather than one per field inside it.
    let private section (name: string) (value: 'T) (decode: 'T -> Result<'a, string list>) =
        if isNull (box value) then
            Error [ $"{file}: {name}: required section is missing" ]
        else
            decode value

    let private pageMeta (key: string) (value: PageMetaDto) =
        if isNull (box value) then
            Error [ $"{file}: pages.{key}: required page metadata is missing" ]
        else
            result {
                let! title = Util.required file $"pages.{key}.title" value.Title
                and! description = Util.required file $"pages.{key}.description" value.Description
                return { PageMeta.Title = title; Description = description }
            }

    let private parse (dto: SiteDto) =
        let person: Person =
            if isNull (box dto.Person) then
                { WorksFor = None; AlumniOf = None; KnowsAbout = [] }
            else
                { WorksFor = Util.optional dto.Person.WorksFor
                  AlumniOf = Util.optional dto.Person.AlumniOf
                  KnowsAbout =
                    Util.listOrEmpty dto.Person.KnowsAbout |> List.filter (String.IsNullOrWhiteSpace >> not) }

        result {
            let! name = Util.required file "name" dto.Name
            and! author = Util.required file "author" dto.Author
            and! tagline = Util.required file "tagline" dto.Tagline
            and! email = Util.required file "email" dto.Email
            and! url = Util.requiredUrl file "url" dto.Url
            and! avatar =
                section "avatar" dto.Avatar (fun avatar ->
                    result {
                        let! path = Util.requiredUrl file "avatar.path" avatar.Path
                        and! alt = Util.required file "avatar.alt" avatar.Alt
                        return { Avatar.Path = path; Alt = alt }
                    })
            and! nav =
                Util.listOrEmpty dto.Nav
                |> List.mapi (fun i item ->
                    result {
                        let! label = Util.required file $"nav[{i}].label" item.Label
                        and! href = Util.requiredUrl file $"nav[{i}].href" item.Href
                        return { NavItem.Label = label; Href = href }
                    })
                |> collectResults
            and! socials =
                Util.listOrEmpty dto.Socials
                |> List.mapi (fun i social ->
                    result {
                        let! name = Util.required file $"socials[{i}].name" social.Name
                        and! href = Util.requiredUrl file $"socials[{i}].href" social.Href
                        return { Social.Name = name; Href = href }
                    })
                |> collectResults
            and! notesOnHome, projectsOnHome =
                section "homepage" dto.Homepage (fun homepage ->
                    Ok(homepage.Notes.GetValueOrDefault 3, homepage.Projects.GetValueOrDefault 3))
            and! pages =
                section "pages" dto.Pages (fun pages ->
                    result {
                        let! notes = pageMeta "notes" pages.Notes
                        and! projects = pageMeta "projects" pages.Projects
                        and! fragrances = pageMeta "fragrances" pages.Fragrances
                        and! tags = pageMeta "tags" pages.Tags

                        return
                            { IndexPages.Notes = notes
                              Projects = projects
                              Fragrances = fragrances
                              Tags = tags }
                    })

            return
                { BaseUrl = url.TrimEnd '/' + "/"
                  Name = name
                  Author = author
                  Tagline = tagline
                  Email = email
                  Avatar = avatar
                  Person = person
                  Nav = nav
                  Socials = socials
                  NotesOnHomepage = notesOnHome
                  ProjectsOnHomepage = projectsOnHome
                  OgDefaultTags = Util.listOrEmpty dto.OgDefaultTags
                  Pages = pages }
        }

    let load (path: string) =
        if not (File.Exists path) then
            Error [ $"{path}: site config not found" ]
        else
            let yaml = File.ReadAllText path

            // parse dereferences list items, which a syntactically valid document can still leave null.
            let parseSafely (dto: SiteDto) =
                try
                    parse dto
                with ex ->
                    Error [ $"{path}: invalid YAML file: {Util.exceptionDetail ex}" ]

            // Unknown keys are reported alongside the field errors rather than instead of them. The allowed
            // keys come from SiteDto, so a new site.yaml field can't be forgotten in the check.
            result {
                let! dto = Yaml.parse<SiteDto> deserializer path "YAML file" yaml
                let! () = Yaml.rejectUnknownKeysOf<SiteDto> path yaml
                and! config = parseSafely dto
                return config
            }

    let absoluteUrl (config: SiteConfig) (path: string) =
        config.BaseUrl.TrimEnd '/' + "/" + path.TrimStart '/'

    let ogImagePath (collection: string) (id: string) =
        $"/og/{collection}/{id}.png"

    let defaultOgImagePath =
        "/og/default.png"
