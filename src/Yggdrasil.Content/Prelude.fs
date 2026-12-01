namespace Yggdrasil.Content

[<AutoOpen>]
module Prelude =

    type ResultBuilder() =
        
        member _.Bind(x, f) =
            Result.bind f x

        member _.Return x =
            Ok x
        
        member _.ReturnFrom(x: Result<_, _>) =
            x

        // `let! … and! …` checks independent values together and reports every failure, where a chain
        // of `let!`s would stop at the first. Keep `let!` for steps that need an earlier result.
        member _.MergeSources(left: Result<'a, 'e list>, right: Result<'b, 'e list>) =
            match left, right with
            | Ok l, Ok r -> Ok(l, r)
            | Error l, Error r -> Error(l @ r)
            | Error e, Ok _
            | Ok _, Error e -> Error e

    let result = ResultBuilder()

    // Every value if all succeed, otherwise every error from every failure, in order: one bad entry must not
    // hide the next one's problems.
    let collectResults (results: Result<'a, 'e list> list) =
        match results |> List.choose (function Error e -> Some e | Ok _ -> None) with
        | [] -> Ok(results |> List.choose Result.toOption)
        | errors -> Error(List.concat errors)

    module Result =

        // Turns a list of independent checks' findings into a Result, so it can join a `result { and! }`.
        let ofErrors (errors: 'e list) =
            match errors with
            | [] -> Ok()
            | _ -> Error errors
