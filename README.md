[![NuGet](https://img.shields.io/nuget/v/NetAgents?label=NetAgents&color=0891B2)](https://www.nuget.org/packages/NetAgents/)
[![NuGet](https://img.shields.io/nuget/v/NetAgents.Mcp.Abstractions?label=Abstractions&color=7C3AED)](https://www.nuget.org/packages/NetAgents.Mcp.Abstractions/)
[![NuGet](https://img.shields.io/nuget/v/NetAgents.Mcp.Generator?label=Generator&color=D97706)](https://www.nuget.org/packages/NetAgents.Mcp.Generator/)
[![NuGet](https://img.shields.io/nuget/v/NetAgents.Mcp?label=Runtime&color=059669)](https://www.nuget.org/packages/NetAgents.Mcp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

> **Status (2026-12-09): work in progress, paused until nami is finished.** The next version of
> netagents will be designed with nami in mind. The published packages work as described below;
> no new features land here until then.

# netagents

`.agents` package manager and compile-time MCP server source generator for .NET.

## Packages

| Package | Purpose |
|---------|---------|
| `NetAgents` | CLI tool for bootstrapping, installing, syncing, and trusting `.agents` skill repositories |
| `NetAgents.Mcp.Abstractions` | `[McpServer]` and `[Tool]` marker attributes (`netstandard2.0`) |
| `NetAgents.Mcp.Generator` | Source generator that emits MCP dispatch, schema, metadata, and OTel instrumentation |
| `NetAgents.Mcp` | Runtime: MCP transport, protocol handler, HTTP hosting, well-known discovery |

## Installation

```bash
# CLI tool
dotnet tool install --global NetAgents

# MCP server libraries
dotnet add package NetAgents.Mcp.Abstractions
dotnet add package NetAgents.Mcp.Generator
dotnet add package NetAgents.Mcp
```

## Quick Start

```csharp
using NetAgents.Mcp;

[McpServer("calc-server")]
public partial class CalcServer
{
    [Tool]
    public int Add(int a, int b) => a + b;
}
```

The generator produces MCP dispatch and metadata at build time. The runtime package hosts the server over stdio or HTTP.

```bash
netagents init
netagents add getsentry/dotagents dotagents-qa
netagents install
```

## Related

- [ANcpLua.Roslyn.Utilities](https://github.com/ANcpLua/ANcpLua.Roslyn.Utilities)
