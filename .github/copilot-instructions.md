# Copilot Instructions

## Verified Commands

- There is no package-level build, lint, or test entrypoint checked into this repo. Do not invent `npm`, `pytest`, `make`, or CI commands here.
- Use the repo-local bash scripts as the primary executable surface:
  - `bash .specify/scripts/bash/check-prerequisites.sh --help`
  - `bash .specify/scripts/bash/check-prerequisites.sh --json`
  - `bash .specify/scripts/bash/setup-plan.sh --json`
  - `bash .specify/scripts/bash/create-new-feature.sh --help`
  - `bash .specify/scripts/bash/update-agent-context.sh copilot`
  - `bash .specify/extensions/git/scripts/bash/create-new-feature.sh --help`
  - `bash .specify/extensions/git/scripts/bash/initialize-repo.sh`
  - `bash .specify/extensions/git/scripts/bash/auto-commit.sh <event_name>`

## High-Level Architecture

- This repo is a Spec Kit workspace with GitHub Copilot integration rather than a conventional application package.
- `.github/agents/` and `.github/prompts/` are the Copilot-facing command surface. They describe the `speckit.*` workflows, the expected phases, and when repo scripts are invoked.
- `.specify/scripts/bash/` contains the shared workflow automation. `common.sh` is the path-resolution backbone used by the other scripts to find the effective repo root, current feature, and feature artifact paths.
- `.specify/templates/` holds the source templates for generated work products such as `spec.md`, `plan.md`, `tasks.md`, checklists, and agent-context files.
- `.specify/extensions/git/` is an optional Git workflow layer. It adds branch creation, validation, remote detection, and auto-commit behavior, with hooks enabled through `.specify/extensions.yml` and settings in `.specify/extensions/git/git-config.yml`.
- Feature artifacts live under `specs/<feature>/`. Downstream commands resolve that directory through `SPECIFY_FEATURE_DIRECTORY`, `.specify/feature.json`, or branch-prefix lookup.

## Key Conventions

- Treat the nearest directory containing `.specify/` as the effective project root. The scripts intentionally prefer that over a parent Git root.
- Feature branches are expected to use `NNN-slug` or `YYYYMMDD-HHMMSS-slug`. Several scripts fail fast when run from a branch that does not match that pattern.
- Do not assume the Git branch name and the spec directory name are identical. The workflow allows them to differ; matching is done by persisted feature directory or by shared numeric/timestamp prefix.
- When feature resolution matters, check these in order: `SPECIFY_FEATURE_DIRECTORY`, `.specify/feature.json`, then prefix-based lookup from the current branch.
- `.specify/extensions.yml` has `auto_execute_hooks: true`, so before/after Spec Kit stages may trigger Git extension commands automatically.
- `.vscode/settings.json` explicitly auto-approves terminal execution for `.specify/scripts/bash/` and `.specify/scripts/powershell/`. Prefer those repo-local scripts over ad hoc replacements when automating workflow steps.
- `.specify/scripts/bash/update-agent-context.sh` treats this file as a managed agent-context target. If you update this file later, keep custom repository guidance cleanly separated from any generated sections that Spec Kit may add.
- The active constitution defines the intended product as a C# MCP application built with clean
  architecture and deployed as a Docker image to Azure Kubernetes Service.
- Unless a feature spec explicitly amends the constitution, assume multi-tenant SaaS behavior where
  trusted JWT claims such as `companyId` and `userId` establish tenant context.
- Treat code quality, fail-first testing, UX consistency, measurable performance budgets, and
  tenant-safe cloud delivery as non-negotiable constitutional rules when drafting specs, plans,
  tasks, or implementation guidance.
- For user-facing MCP changes, keep tool names, parameter names, response shapes, validation
  messages, and errors consistent with existing patterns unless a spec explicitly defines a
  replacement.
- Do not suggest work that bypasses clean architecture boundaries, weakens tenant isolation, or
  omits Docker/AKS delivery, telemetry, or performance validation for affected paths.
- Prefer generated plans and task breakdowns that preserve `src/Domain`, `src/Application`,
  `src/Infrastructure`, `src/Host`, corresponding tests, and deployment artifacts under `deploy/`.

## Active Technologies
- C# 13 on .NET 10 LTS with nullable reference types enabled + ASP.NET Core, MCP .NET protocol/server SDK with streamable HTTP support, (001-deliver-mcp-gateway)
- No feature-owned OLTP database in v1; authoritative tenant identity configuration, (001-deliver-mcp-gateway)
- C# 13 / .NET 10 LTS + ASP.NET Core, `ModelContextProtocol.AspNetCore`, `ModelContextProtocol` attributed tool APIs, JWT validation components, OpenTelemetry, Azure.Identity (001-deliver-mcp-gateway)
- No feature-owned transactional store; upstream platform services remain authoritative; optional Redis only for shared throttling/coordination concerns (001-deliver-mcp-gateway)

## Recent Changes
- 001-deliver-mcp-gateway: Added C# 13 on .NET 10 LTS with nullable reference types enabled + ASP.NET Core, MCP .NET protocol/server SDK with streamable HTTP support,
