# DevHangar

Self-hosted web app (C# / ASP.NET Core + SQLite backend, SvelteKit + Tailwind + Skeleton frontend) that manages devcontainer workspaces on a Docker host.

- Architecture, decisions and milestones: [docs/DESIGN.md](docs/DESIGN.md). Work on one milestone at a time.
- **Coding standards are mandatory: [docs/CODING_STANDARDS.md](docs/CODING_STANDARDS.md).** Read it before writing any code. Key points: always use braces, no crammed one-liners or deeply nested calls (write a named method), no `Method().Property` chaining, no arbitrary line-length wrapping, blank lines to separate logical blocks, comments only when they add clarity.
