---
description: Export a mesh asset and report where it was saved
argument-hint: <package path>
---

Call `export_mesh` with `package_path` set to "$ARGUMENTS". Default `mesh_format` (UEFormat) is
usually right; only override it if the user asks for PSK/PSKX (`ActorX`) or glTF (`Gltf2`).

If the tool returns `MULTIPLE_MESHES_FOUND`, list the candidate export names for the user and ask
which one to export (or export all of them only if the user explicitly asks for "all meshes in this
package" - never assume "all" silently, per the broad-export safeguard this tool enforces).

Report the returned `absolute_path` back to the user clearly - that's the actual deliverable.
