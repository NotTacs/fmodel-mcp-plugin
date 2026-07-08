---
description: Read a package's exports as JSON and summarize it
argument-hint: <package path>
---

Call `read_asset_json` with `package_path` set to "$ARGUMENTS" (resolve via `search_packages` first
if it's not an exact path). If the package has many exports, consider passing `object_name` to focus
on the one the user actually cares about instead of dumping everything.

If the response has `truncated: true`, tell the user the JSON was cut off and offer to fetch a
specific sub-section (via `object_name`) instead of the whole package.

Summarize the structure (top-level keys, notable properties) before pasting large JSON blocks -
don't just dump the raw JSON as your entire response.
