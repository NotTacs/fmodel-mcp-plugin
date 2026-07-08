---
description: Search for packages/assets in the active FModel instance
argument-hint: <query or path prefix>
---

Before searching, call `get_active_instance` to confirm an instance is mounted. If none is active,
call `list_instances` and ask the user which to activate (or activate the only sensible match),
then `set_active_instance`.

Then call `search_packages` using "$ARGUMENTS" as the `query` (or `path_prefix` if it looks like a
directory path, e.g. starts with `/Game/`). Keep `resolve_class` off for the first pass over a large
result set; only turn it on (and narrow the search further if needed) once the user wants to know
asset classes / has_mesh / has_blueprint for a short list of candidates.

Summarize results as a table (package_path, asset_name, extension). Mention `truncated`/`totalMatchCount`
if the result was capped, and suggest a narrower query rather than raising `limit` blindly.
