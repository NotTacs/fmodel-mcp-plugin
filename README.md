# fmodel-mcp-plugin
Vibe coded fmodel compatibility with claude

## Install

This repo is also its own marketplace. In Claude Code:

```
/plugin marketplace add NotTacs/fmodel-mcp-plugin
/plugin install fmodel-tools@fmodel-marketplace
```

Requires the .NET 10 SDK - that's the only manual prerequisite. Everything else is automatic:
`.mcp.json` launches the server through `server/ensure-built.ps1`, which builds it on first launch
(one-time, a minute or two) and self-heals the vendored CUE4Parse source if it's missing (falls back
to downloading it directly from GitHub if git submodule content wasn't preserved by the plugin
install). Every launch after the first is instant since the build is already there.

CUE4Parse/CUE4Parse-Conversion (FModel's parsing/export engine) are vendored in-repo as a git
submodule under `server/vendor/CUE4Parse` - no separate FModel checkout needed. If you're setting
this up manually rather than through `/plugin install`, clone with submodules:

```
git clone --recurse-submodules https://github.com/NotTacs/fmodel-mcp-plugin
```

(If you already cloned without `--recurse-submodules`, run `git submodule update --init --recursive`,
or just let `ensure-built.ps1` handle it on first launch.)

CUE4Parse is by [FabianFG](https://github.com/FabianFG/CUE4Parse), licensed Apache-2.0.
