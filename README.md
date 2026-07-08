# fmodel-mcp-plugin
Vibe coded fmodel compatibility with claude

## Install

This repo is also its own marketplace. In Claude Code:

```
/plugin marketplace add NotTacs/fmodel-mcp-plugin
/plugin install fmodel-tools@fmodel-marketplace
```

Requires the .NET 10 SDK. CUE4Parse/CUE4Parse-Conversion (FModel's parsing/export engine) are vendored
in-repo as a git submodule under `server/vendor/CUE4Parse` - no separate FModel checkout needed. Clone
with submodules, then build:

```
git clone --recurse-submodules https://github.com/NotTacs/fmodel-mcp-plugin
cd fmodel-mcp-plugin/server
dotnet build -c Release
```

If you already cloned without `--recurse-submodules`, run `git submodule update --init --recursive` first.

CUE4Parse is by [FabianFG](https://github.com/FabianFG/CUE4Parse), licensed Apache-2.0.
