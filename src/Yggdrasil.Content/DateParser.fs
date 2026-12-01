namespace Yggdrasil.Content

open System
open System.Globalization

module DateParser =

    let private parseIso (path: string) (field: string) (value: string) =
        match DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None) with
        | true, date -> Ok date
        | _ -> Error [ $"{path}: {field}: invalid ISO date \"{value}\"" ]

    // Both take the raw frontmatter value, which is null when the key is absent.
    let tryParse (path: string) (field: string) (value: string) =
        if String.IsNullOrWhiteSpace value then
            Error [ $"{path}: {field}: required date is missing" ]
        else
            parseIso path field value

    let tryParseOptional (path: string) (field: string) (value: string) =
        if String.IsNullOrWhiteSpace value then
            Ok None
        else
            parseIso path field value |> Result.map Some

    let toIsoDate (date: DateOnly) =
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)

    let toIsoDatetime (date: DateOnly) =
        toIsoDate date + "T00:00:00.000Z"
