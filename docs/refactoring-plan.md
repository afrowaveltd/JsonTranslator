# JsonTranslator Refactoring Plan

## Current Refactoring Goals

1. Replace blocking async code paths with cancellable asynchronous flows.
2. Move configuration to validated options and modern host registration.
3. Simplify translation orchestration so server failover is deterministic and testable.
4. Harden file and FTP storage handling with safer serialization and logging.
5. Require XML documentation in the main project.
6. Add an xUnit test project with NSubstitute-based unit coverage for the critical services.

## Target Architecture

- `Worker` remains the orchestration entry point and uses `PeriodicTimer`.
- `ApiService` handles translation batching and server failover without shared mutable buffers.
- `TranslationServerClient` isolates HTTP calls to translation servers.
- `SourcesService` is responsible for source discovery, workload calculation, and result persistence.
- `FileService` and `FtpService` own storage concerns only.
- `ServiceSettings` becomes a validated options object.

## Future Extension for Other File Types

The next clean extension point should be an abstraction such as `ITranslationDocumentHandler`:

- `JsonTranslationDocumentHandler`
- `MarkdownTranslationDocumentHandler`
- `HtmlTranslationDocumentHandler`
- `PlainTextTranslationDocumentHandler`

Recommended routing strategy:

1. Add a source-level format setting.
2. Resolve the handler by format.
3. Normalize each document type into a shared key/value translation model.
4. Rehydrate back to the original document shape during save.

This keeps the current translation pipeline reusable while allowing format-specific parsing rules later.