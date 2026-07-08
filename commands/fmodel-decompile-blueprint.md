---
description: Decompile a Blueprint package and summarize its logic
argument-hint: <package path>
---

Call `decompile_blueprint` with `package_path` set to "$ARGUMENTS". If it's not a full path, use
`search_packages` first to resolve it (prefer exact/close matches on the Blueprint's name).

If the tool returns error code `DECOMPILE_OPTION_DISABLED`, explain to the user that FModel's "Show
Decompile Option" setting is off and that they can either enable it in FModel (Settings > Advanced
Options) or explicitly ask you to bypass the check (`force=true`) - do not pass `force=true` without
the user asking for it, since it overrides a setting they intentionally control.

Once you have the pseudocode, don't just paste it verbatim - summarize what the Blueprint's graph
actually does (event flow, key function calls, branching) in plain English, then offer to show the
full pseudocode if the user wants it.
