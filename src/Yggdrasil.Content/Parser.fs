namespace Yggdrasil.Content

open System
open System.Text.RegularExpressions

open YamlDotNet.Serialization
open YamlDotNet.Serialization.NamingConventions

[<CLIMutable>]
type FrontmatterDto =
    { Title: string
      Description: string
      Date: string
      [<YamlMember(Alias = "updatedDate")>]
      UpdatedDate: string
      Tags: string[]
      Draft: Nullable<bool>
      Featured: Nullable<bool>
      Heading: string
      Emoji: string
      [<YamlMember(Alias = "demoURL")>]
      DemoUrl: string
      [<YamlMember(Alias = "repoURL")>]
      RepoUrl: string }

module Parser =

    let private delimiter =
        Regex(@"^---\s*$", RegexOptions.Multiline)

    let split (path: string) (contents: string) =
        match delimiter.Split(contents, 3) with
        | [| ""; frontmatter; body |] -> Ok(frontmatter, body.TrimStart '\n')
        | _ -> Error [ $"{path}: expected YAML frontmatter delimited by ---" ]

    let private deserializer =
        DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build()

    let deserialize (path: string) (frontmatter: string) =
        Yaml.parse<FrontmatterDto> deserializer path "YAML frontmatter" frontmatter

    let pageKeys = set [ "title"; "description"; "heading"; "emoji" ]

    let noteKeys =
        set [ "title"; "description"; "date"; "updatedDate"; "tags"; "draft"; "featured" ]

    let projectKeys = Set.union noteKeys (set [ "demoURL"; "repoURL" ])

    // The rendered body arrives as a Result so that image and code-fence errors are reported together
    // with any frontmatter errors in the same file.
    let decodeNote path id (dto: FrontmatterDto) rawBody (renderedBody: Result<string, string list>) =
        result {
            let! title = Util.required path "title" dto.Title
            and! description = Util.required path "description" dto.Description
            and! date = DateParser.tryParse path "date" dto.Date
            and! updatedDate = DateParser.tryParseOptional path "updatedDate" dto.UpdatedDate
            and! body = renderedBody

            return
                { Id = id
                  Title = title
                  Description = description
                  Date = date
                  UpdatedDate = updatedDate
                  Body = body
                  ReadingTime = Util.readingTime rawBody
                  Tags = Util.listOrEmpty dto.Tags
                  Draft = dto.Draft.GetValueOrDefault false
                  Featured = dto.Featured.GetValueOrDefault false }
        }

    let decodePage path id (dto: FrontmatterDto) (renderedBody: Result<string, string list>) =
        result {
            let! title = Util.required path "title" dto.Title
            and! description = Util.required path "description" dto.Description
            and! body = renderedBody

            return
                { Id = id
                  Title = title
                  Description = description
                  Heading = defaultArg (Util.optional dto.Heading) title
                  Emoji = Util.optional dto.Emoji
                  Body = body }
        }

    let decodeProject path id (dto: FrontmatterDto) rawBody (renderedBody: Result<string, string list>) =
        result {
            let! note = decodeNote path id dto rawBody renderedBody
            and! demoUrl = Util.optionalUrl path "demoURL" dto.DemoUrl
            and! repoUrl = Util.optionalUrl path "repoURL" dto.RepoUrl

            return
                { Article = note
                  DemoUrl = demoUrl
                  RepoUrl = repoUrl }
        }
