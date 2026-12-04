- **`EncinaError` is a sealed record** (#4567). It is now a sealed record (a reference type with value equality) instead of a readonly record struct.

- **`EncinaError.ToString()` hides the message** (#4567). It prints only the error code and the exception type, never the message.

- **`EncinaError` extensions guard null** (#4567). The public `EncinaError` extension methods (`GetCode`, `GetCategory`, `GetCause`, `GetDetails`, `GetMetadata`, `GetStatusCode`, `GetResponseHeaders`), and the host extensions `ToProblemDetails` and `ToActionResult` (ASP.NET Core) and `ToProblemDetailsResponse` (AWS Lambda and Azure Functions), throw `ArgumentNullException` for a null error.
