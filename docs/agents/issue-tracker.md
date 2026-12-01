# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues. Use the `gh` CLI for all operations.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body "..."`. Use a here-string for multi-line bodies.
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments`.
- **Blocking**: `gh issue create --blocked-by <n>` when the GitHub CLI supports it.
- **Comment**: `gh issue comment <number> --body "..."`.
- **Labels**: `gh issue edit <number> --add-label "..."`.
- **Close**: comment, then `gh issue close <number>`.

File issues only in `mafzalkalwardev/ptcl-dialer`.

## Pull requests as a triage surface

**PRs as a request surface: no.**
