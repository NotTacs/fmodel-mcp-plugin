---
description: List FModel-configured game instances and optionally select one as active
---

Call the `list_instances` MCP tool from the `fmodel` server. Present the results as a table with
name, engine version, whether an AES key is configured, and whether the directory still exists on
disk. Flag any `is_live: true` entries as unsupported for automated tooling (they require FModel's
own manifest-download flow) instead of trying to select them.

If the user named a specific game in their request (e.g. "the one for Fortnite"), match it against
the `name` field and call `set_active_instance` with its `id` once you've confirmed the match with
the user. If exactly one instance matches unambiguously, you may proceed without asking.
