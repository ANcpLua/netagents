# CLAUDE.md

**Scope:** This repository root and all child directories unless a deeper `CLAUDE.md` overrides it.

## Role of this repository

This is the source of truth for `netagents`, the `.agents` package manager and compile-time MCP server source generator.

## State and direction (2026-12-09)

Paused until nami is a finished product; the next version of netagents is designed with nami in
mind. Until an order says otherwise, keep the repository as it is: no features, no refactoring, no
framework adoption. The README says the same to outside readers, and Dependabot's version updates
are switched off in `.github/dependabot.yml` (`open-pull-requests-limit: 0`); switch them back on
when work resumes.

What is known for the restart:

- Direction: build the core on Microsoft Agent Framework, starting from its Anthropic provider
  samples (`github.com/microsoft/agent-framework`, `dotnet/samples/02-agents/AgentProviders/anthropic`).
- Native AOT decides what can come in. The CLI is published with `PublishAot` (Release, in
  `NetAgents.csproj`). A telemetry package is not an AOT problem as such: measured with RefTrace on
  2026-12-09 (`ref aot inspect`), the `net11.0` builds of OpenTelemetry, OpenTelemetry.Api,
  OpenTelemetry.Extensions.Hosting and OpenTelemetry.Exporter.OpenTelemetryProtocol 1.21.0 all
  declare AOT compatibility, and nami's AOT-published project references the last two. Which
  packages Microsoft Agent Framework brings in, and whether any of them breaks AOT, is not
  measured. Check each one before it goes in: `ref why <package>` for what brings it into the
  graph, `ref aot inspect <dll>` for its declaration, `ref aot publish <project>` for the proof.
- The test stack (xunit v3, AwesomeAssertions) is out of date against the other repositories,
  which test with MSTest on Microsoft.Testing.Platform; replace it when work resumes.
- The MCP generator, its attributes and its runtime carry the IDs `NetAgents.Mcp.Generator`,
  `NetAgents.Mcp.Abstractions` and `NetAgents.Mcp` since 0.4.0. Whether they stay or give way to
  the framework is part of the restart, not decided now. The CLI's `mcp serve` is their only user
  here.
- nami references nothing from this repository (checked at nami `4ad5853`).

Publishing goes through nuget.org trusted publishing: the policy `netagents` covers the repository
`ANcpLua/netagents`, the workflow `nuget-publish.yml`, the environment `nuget` and every package ID
that starts with `NetAgents`. A package ID outside that prefix needs the policy changed on
nuget.org, which the agent doing the release does itself.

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

- The packages target .NET 10: `NetAgents` and `NetAgents.Mcp` are `net10.0`.
- `NetAgents.Mcp.Abstractions` and `NetAgents.Mcp.Generator` stay `netstandard2.0`.
- The SDK is 11.0.100 (`global.json`, since 2026-12-05), so the compiler speaks C# 15. `ANcpLua.Roslyn.Utilities`
  moved to .NET 11 on 2026-11-23 and its `.Testing` project targets only `net11.0`; the three test projects target
  `net11.0` with it.

## Build and verification

- `dotnet build`
- `dotnet test --project tests/NetAgents.Tests/NetAgents.Tests.csproj`
- `dotnet test --project tests/NetAgents.Mcp.Generator.Tests/NetAgents.Mcp.Generator.Tests.csproj`
- `dotnet test --project tests/NetAgents.Mcp.Tests/NetAgents.Mcp.Tests.csproj`

## Architecture map

```text
src/
├── NetAgents/                     # CLI tool (dotnet tool)
│   ├── Program.cs                 # CLI entry point, command routing
│   ├── Scope.cs                   # Project/user scope resolution
│   ├── Cli/Commands/              # init, install, add, remove, sync, list, mcp, trust, doctor
│   ├── Mcp/                       # NetAgentsMcpServer — MCP server via NetAgents.Mcp
│   ├── Agents/                    # Agent definitions, MCP/hook config writers
│   ├── Config/                    # agents.toml schema, loader, writer
│   ├── Lockfile/                  # agents.lock schema, loader, writer
│   ├── Skills/                    # SKILL.md loader, discovery, resolver
│   ├── Sources/                   # GitSource, LocalSource, SkillCache
│   ├── Symlinks/                  # Symlink creation/management
│   ├── Trust/                     # Trust policy validation
│   ├── Gitignore/                 # .agents/.gitignore generation
│   └── Utils/                     # ProcessRunner, FileSystem helpers
├── NetAgents.Mcp.Abstractions/    # [McpServer], [Tool] marker attributes (netstandard2.0)
├── NetAgents.Mcp.Generator/       # IIncrementalGenerator: Extraction -> Models -> Generation
│   ├── Extraction/                # ServerExtractor, ToolExtractor, ParameterExtractor
│   ├── Models/                    # ServerModel, ToolModel, ToolParameterModel (value-equatable)
│   └── Generation/                # DispatchEmitter, SchemaEmitter, OTelEmitter, JsonContextEmitter, MetadataEmitter
└── NetAgents.Mcp/                 # Runtime: McpHost (stdio), McpEndpoints (HTTP), McpProtocolHandler (JSON-RPC), Tasks/

tests/
├── NetAgents.Tests/
├── NetAgents.Mcp.Generator.Tests/
└── NetAgents.Mcp.Tests/

shared/Polyfills/                  # netstandard2.0 polyfills for Abstractions + Generator
```

## Relationship to official MCP C# SDK

- NetAgents.Mcp is a compile-time source generator — no DI container, no runtime reflection.
- `McpEndpoints.MapMcpServer<T>()` ≈ official SDK `MapMcp()`.
- Official SDK's `AddMcpServer()`/`WithHttpTransport()`/`WithTools<T>()` DI pattern has no equivalent — tools are wired at compile time.
- Official SDK experimental `RunSessionHandler` is not applicable (stateless HTTP POST, no sessions).
- Tasks (`MCPEXP001`) implemented in `NetAgents.Mcp.Tasks` — `IMcpTaskStore`, `InMemoryMcpTaskStore`, protocol methods.
- `[Experimental]` polyfill exists in `shared/Polyfills/` but must NOT be applied to types consumed by `NetAgents.Mcp` runtime — the internal polyfill metadata leaks to net10.0 consumers and causes NAEXP errors that cannot be suppressed per repo rules.

## Cross-repo dependencies

- `NetAgents.Mcp.Generator` -> `ANcpLua.Roslyn.Utilities`
- `NetAgents.Mcp.Generator.Tests` -> `ANcpLua.Roslyn.Utilities.Testing`
- `NetAgents` and `NetAgents.Mcp.Tests` load `ANcpLua.Roslyn.Utilities` as an analyzer, next to the generator.

These resolve to `../ANcpLua.Roslyn.Utilities/` as a sibling repo on disk. CI checks out that repository's `main` as
it stands at run time, so a breaking change there fails this repository's next run. Every CI run from 2026-10-11 to
2026-12-03 failed that way: on its `net11.0` targets, on `AwaitableContext` (removed there 2026-04-21) and on
`.Testing.AgentTesting` (moved out 2026-04-19). `NetAgents.Mcp.Tests` keeps its span collector in
`McpProtocolEndToEndTests`; the successor package `ANcpLua.Agents.Testing` 2.0.7 would bring 18 dependencies,
among them xunit.v3 4.0.

## Code style defaults

- File-scoped namespaces and primary constructors.
- Early returns, pattern matching, and switch expressions.
- Tomlyn for TOML and Spectre.Console for terminal UI.
- Roslyn generators use `IIncrementalGenerator`, `ForAttributeWithMetadataName`, and value-equatable models.
- xUnit v3 with `dotnet test --project <path>`.
