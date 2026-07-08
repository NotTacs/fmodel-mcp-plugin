---
name: fmodel-toolkit
description: How to use the fmodel MCP server's tools together (instance selection, search, JSON reads, Blueprint decompilation, mesh export) against a local FModel/CUE4Parse-backed game archive.
---

# FModel toolkit

This plugin exposes a local MCP server (`fmodel`) that mounts the same game archives FModel itself
is configured for, by reusing FModel's own settings file and CUE4Parse/CUE4Parse-Conversion (the
same parsing/export libraries FModel is built on) - it does not re-implement Unreal asset parsing.

## Tools

- `list_instances` - every game directory FModel has configured, from FModel's own AppSettings.json.
- `set_active_instance(instance_id, mappings_path?, force?)` - mounts one instance; all other tools
  operate on whichever instance is currently active (single active instance per server process).
- `get_active_instance` - confirms what's mounted and reports mount health (archives, AES keys, mappings).
- `search_packages(query?, path_prefix?, extensions?, limit?, offset?, resolve_class?)` - fast path-only
  search by default; `resolve_class=true` also loads each match to report its class, capped at 50
  results because that requires actually opening every matched package.
- `read_asset_json(package_path, object_name?, max_chars?)` - exports serialized as JSON, truncated
  with a summary if huge.
- `decompile_blueprint(package_path, force?)` - pseudo-C++ via CUE4Parse's Kismet decompiler; gated by
  FModel's own "Show Decompile Option" setting unless the user asks you to bypass it.
- `export_mesh(package_path, object_name?, mesh_format?, output_directory?)` - StaticMesh/SkeletalMesh/
  Skeleton export via CUE4Parse-Conversion; supports ActorX (psk/pskx), Gltf2, UEFormat.

## Workflow conventions

1. **Always confirm an active instance first.** Call `get_active_instance`; if none is active, call
   `list_instances` and either ask the user which one, or pick the single obvious match.
2. **Resolve paths via search before acting.** Don't guess a `package_path` - use `search_packages`
   to find the exact path, especially before `decompile_blueprint` or `export_mesh`.
3. **Every tool returns either a result object or `{ "error": { code, message, details } }`.** Read
   `error.code` to decide what to tell the user - it's designed to be explained directly, not just
   surfaced as a raw failure.
4. **Respect the built-in safeguards rather than working around them**: `resolve_class`'s 50-result
   cap, `MULTIPLE_MESHES_FOUND` requiring an explicit `object_name`, and `DECOMPILE_OPTION_DISABLED`
   requiring an explicit `force=true` are all intentional - narrow the request or ask the user, don't
   silently retry with a broader unsafe parameter.
5. **Live instances are unsupported.** Anything flagged `is_live: true` (Fortnite [LIVE], VALORANT
   [LIVE]) needs FModel's own manifest-download flow and will fail with `LIVE_INSTANCE_UNSUPPORTED`.
