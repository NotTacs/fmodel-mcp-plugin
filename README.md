# fmodel-mcp-plugin
Vibe coded fmodel compatibility with claude

## Install

This repo is also its own marketplace. In Claude Code:

```
/plugin marketplace add NotTacs/fmodel-mcp-plugin
/plugin install fmodel-tools@fmodel-marketplace
```

Requires the .NET 10 SDK to build the MCP server (`cd server && dotnet build -c Release`) - see
`server/FModelMcpServer.csproj` if your FModel checkout isn't at the default path it expects.
