# Crystallography.Mcp

Shared MCP (Model Context Protocol) server infrastructure for ReciPro and its sister applications.

- stdio server host that keeps standard output reserved for the protocol
- tool call plumbing (`McpTools`), result storage and manifests (`ResultStore`), disclosure rules for user data (`Disclosure`)
- common crystal tools: `resolve_crystal`, `search_crystals`, `import_input`, `crystal_structure`, `crystal_geometry`, `powder_pattern`
- registration window for Claude and Codex clients (`Setup/`)

Each application supplies its name, version, instructions and tool table through `McpApplication`.
The library depends only on [Crystallography](https://github.com/seto77/Crystallography).

## How it is used

This repository is a submodule of each application, next to the Crystallography submodule:

```
<application>/
  Crystallography/        (submodule)
  Crystallography.Mcp/    (submodule, this repository)
```

`Crystallography.Mcp.csproj` refers to `..\Crystallography\Crystallography.csproj`, so it builds only inside such an application.
It does not contain Crystallography as a submodule of its own.
