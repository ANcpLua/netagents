# CLAUDE.md

**Scope:** This repository root and all child directories unless a deeper `CLAUDE.md` overrides it.

## Role of this repository

This is the source of truth for `netagents`, the `.agents` package manager and compile-time MCP server source generator.

## State and direction (2026-12-09)

Under heavy development and not a current focus. Keep the repository healthy (the gate below green,
`main` pushed, the last tag published) and take on nothing larger without an order for it. The move
to the .NET 11 SDK and the releases 0.3.0 and 0.3.1 of 2026-12-09 were routine maintenance, not the
start of new work.

Planned, each a large piece of work that waits for its own order:

- Build the core on Microsoft Agent Framework. Its Anthropic provider samples are the starting point:
  `github.com/microsoft/agent-framework`, `dotnet/samples/02-agents/AgentProviders/anthropic`.
- Remove the Qyl parts (`Qyl.Agents`, `Qyl.Agents.Abstractions`, `Qyl.Agents.Generator`,
  `Qyl.ChatKit`). qyl is archived. nami, which is headed for the Claude Directory, references neither
  them nor netagents (checked 2026-12-09 at nami `4ad5853`) and is to stay free of that dependency.
- Rewrite this file for that state, and add a `GEMINI.md` when agy works here.

Publishing goes through nuget.org trusted publishing. The policy `netagents` (repository
`ANcpLua/netagents`, workflow `nuget-publish.yml`, environment `nuget`, packages `NetAgents` and
`Qyl.Agents*`) was created on 2026-12-09, after the release of 0.3.0 failed with "No matching trust
policy". A package under another ID needs that policy widened on nuget.org first.

## Hard rules

- Prefer the existing CLI, generator, runtime, and symlink patterns before inventing new abstractions.
- Keep cross-repo integration with `ANcpLua.Roslyn.Utilities` explicit and local.
- Preserve public behavior unless there is a clear correctness reason to change it.
- Use `System.Text.Json`, `TimeProvider.System`, `[GeneratedRegex]`, and `Lock` consistently with existing code.

## Preferred toolchain

- **Source search/edit/builds:** `mcp__rider__*` tools when available.
- **UI verification:** `mcp__playwright__*` tools.
- **Build/test commands:** use the repo's existing `dotnet` commands unless the user asks for something narrower.

## Runtime/compiler context

- The packages target .NET 10: `NetAgents`, `Qyl.Agents` and `Qyl.ChatKit` are `net10.0`.
- `Qyl.Agents.Abstractions` and `Qyl.Agents.Generator` stay `netstandard2.0`.
- The SDK is 11.0.100 (`global.json`, since 2026-12-05), so the compiler speaks C# 15. `ANcpLua.Roslyn.Utilities`
  moved to .NET 11 on 2026-11-23 and its `.Testing` project targets only `net11.0`; the three test projects target
  `net11.0` with it.

## Build and verification

- `dotnet build`
- `dotnet test --project tests/NetAgents.Tests/NetAgents.Tests.csproj`
- `dotnet test --project tests/Qyl.Agents.Generator.Tests/Qyl.Agents.Generator.Tests.csproj`
- `dotnet test --project tests/Qyl.Agents.Tests/Qyl.Agents.Tests.csproj`

## Architecture map

```text
src/
├── NetAgents/                     # CLI tool (dotnet tool)
│   ├── Program.cs                 # CLI entry point, command routing
│   ├── Scope.cs                   # Project/user scope resolution
│   ├── Cli/Commands/              # init, install, add, remove, sync, list, mcp, trust, doctor
│   ├── Mcp/                       # NetAgentsMcpServer — MCP server via Qyl.Agents
│   ├── Agents/                    # Agent definitions, MCP/hook config writers
│   ├── Config/                    # agents.toml schema, loader, writer
│   ├── Lockfile/                  # agents.lock schema, loader, writer
│   ├── Skills/                    # SKILL.md loader, discovery, resolver
│   ├── Sources/                   # GitSource, LocalSource, SkillCache
│   ├── Symlinks/                  # Symlink creation/management
│   ├── Trust/                     # Trust policy validation
│   ├── Gitignore/                 # .agents/.gitignore generation
│   └── Utils/                     # ProcessRunner, FileSystem helpers
├── Qyl.Agents.Abstractions/       # [McpServer], [Tool] marker attributes (netstandard2.0)
├── Qyl.Agents.Generator/          # IIncrementalGenerator: Extraction -> Models -> Generation
│   ├── Extraction/                # ServerExtractor, ToolExtractor, ParameterExtractor
│   ├── Models/                    # ServerModel, ToolModel, ToolParameterModel (value-equatable)
│   └── Generation/                # DispatchEmitter, SchemaEmitter, OTelEmitter, JsonContextEmitter, MetadataEmitter
└── Qyl.Agents/                    # Runtime: McpHost (stdio), McpEndpoints (HTTP), McpProtocolHandler (JSON-RPC), Tasks/

tests/
├── NetAgents.Tests/
├── Qyl.Agents.Generator.Tests/
└── Qyl.Agents.Tests/

shared/Polyfills/                  # netstandard2.0 polyfills for Abstractions + Generator
```

## Relationship to official MCP C# SDK

- Qyl.Agents is a compile-time source generator — no DI container, no runtime reflection.
- `McpEndpoints.MapMcpServer<T>()` ≈ official SDK `MapMcp()`.
- Official SDK's `AddMcpServer()`/`WithHttpTransport()`/`WithTools<T>()` DI pattern has no equivalent — tools are wired at compile time.
- Official SDK experimental `RunSessionHandler` is not applicable (stateless HTTP POST, no sessions).
- Tasks (`MCPEXP001`) implemented in `Qyl.Agents.Tasks` — `IMcpTaskStore`, `InMemoryMcpTaskStore`, protocol methods.
- `[Experimental]` polyfill exists in `shared/Polyfills/` but must NOT be applied to types consumed by `Qyl.Agents` runtime — the internal polyfill metadata leaks to net10.0 consumers and causes QYLEXP errors that cannot be suppressed per repo rules.

## Cross-repo dependencies

- `Qyl.Agents.Generator` -> `ANcpLua.Roslyn.Utilities`
- `Qyl.Agents.Generator.Tests` -> `ANcpLua.Roslyn.Utilities.Testing`
- `NetAgents` and `Qyl.Agents.Tests` load `ANcpLua.Roslyn.Utilities` as an analyzer, next to the generator.

These resolve to `../ANcpLua.Roslyn.Utilities/` as a sibling repo on disk. CI checks out that repository's `main` as
it stands at run time, so a breaking change there fails this repository's next run. Every CI run from 2026-10-11 to
2026-12-03 failed that way: on its `net11.0` targets, on `AwaitableContext` (removed there 2026-04-21) and on
`.Testing.AgentTesting` (moved out 2026-04-19). `Qyl.Agents.Tests` keeps its span collector in
`McpProtocolEndToEndTests`; the successor package `ANcpLua.Agents.Testing` 2.0.7 would bring 18 dependencies,
among them xunit.v3 4.0.

## Code style defaults

- File-scoped namespaces and primary constructors.
- Early returns, pattern matching, and switch expressions.
- Tomlyn for TOML and Spectre.Console for terminal UI.
- Roslyn generators use `IIncrementalGenerator`, `ForAttributeWithMetadataName`, and value-equatable models.
- xUnit v3 with `dotnet test --project <path>`.
