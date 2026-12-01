namespace Yggdrasil.Content

open System

type Page =
    { Id: string
      Title: string
      Description: string
      Heading: string
      Emoji: string option
      Body: string }

// What notes and projects have in common: everything a dated, tagged piece of writing needs.
type Article =
    { Id: string
      Title: string
      Description: string
      Date: DateOnly
      UpdatedDate: DateOnly option
      Body: string
      ReadingTime: string
      Tags: string list
      Draft: bool
      Featured: bool }

    member this.LastModified = defaultArg this.UpdatedDate this.Date

type Note = Article

type Project =
    { Article: Article
      DemoUrl: string option
      RepoUrl: string option }

[<RequireQualifiedAccess>]
type FeedEntry =
    | Note of Note
    | Project of Project

    member this.Article =
        match this with
        | Note n -> n
        | Project p -> p.Article

    // The URL segment and OG-card folder the entry lives under.
    member this.Collection =
        match this with
        | Note _ -> "notes"
        | Project _ -> "projects"

    member this.Path = $"/{this.Collection}/{this.Article.Id}"

type Fragrance =
    { Id: string
      Name: string
      House: string
      Url: string
      Rating: float option
      Note: string option
      Concentration: string option
      Image: string
      Image2x: string
      Wishlist: bool
      Draft: bool }
