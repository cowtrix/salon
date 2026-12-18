# Skills as a step feature, and the Blazor skills

No plan owes these (choice 152 of SAL-TK-548, 2026-12-18). Checked in `src/` on 2026-12-18:
steps declare no skills and `salon.json` lists no skill sources. Salon starts agents clean
(Claude Code with slash commands disabled, Codex with plugins off and user config ignored), so a
project's installed plugins do not reach a step. An earlier expectation that headless agents would
load them does not hold as salon starts them.

## Skills in a workflow step

Skills are provider-neutral packages: `dotnet/skills` ships the same ones for Claude Code, Codex
and Cursor. So "which skills a step has" can be part of a step, beside its role and model:

- a step declares the skills it needs
- `salon.json` lists the skill sources the project trusts
- the adapter makes them available in the provider's way, or reports by a capability flag that it
  cannot
- skills are instructions an agent follows, so agents cannot change them, as they cannot change
  the configuration

## The Blazor plugin, reviewed 2026-11-24

`github.com/dotnet/skills`, plugin `dotnet-blazor` 0.1.3, MIT, .NET Foundation, ten skills. It is
a different marketplace from `Aaronontheweb/dotnet-skills` and they do not overlap on components.
Only `create-blazor-project` was read in full.

| Skill | Use for salon's UI |
|---|---|
| `plan-ui-change` | Decomposing the task view |
| `author-component` | Async and disposal rules for components on a live stream |
| `coordinate-components` | Shared state through a scoped service with change events |
| `support-prerendering` | Double loads and flicker |
| `use-js-interop` | Pan and zoom, scroll-follow, clipboard |
| `collect-user-input` | Decisions, the chat box, forms |
| `fetch-and-send-data` | Little, in Interactive Server mode |
| `configure-auth` | Only if the server listens beyond localhost |

Proposed for building salon: install it at project scope, with `/plugin marketplace add
dotnet/skills` and `/plugin install dotnet-blazor@dotnet-agent-skills`. It was not done when
written, and this check found no mention of it under `.claude/`. Not reviewed: `dotnet-aspnetcore`,
`dotnet-ai`, `dotnet-test`. At 0.1.x the skills may change.
