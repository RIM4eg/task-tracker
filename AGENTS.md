# Agent Instructions

## Git Workflow

- `master` is the stable, release-ready branch.
- `develop` is the integration branch.
- Never commit directly to `master` or `develop`.
- Create a separate branch from `develop` for each feature, fix, or refactoring.
- Use branch naming conventions:
  - `feature/<description>`
  - `fix/<description>`
  - `refactor/<description>`
  - `chore/<description>`

## Commit Policy

- Maintain exactly one atomic commit per feature branch.
- Amend the existing commit when addressing feedback or correcting implementation details.
- Do not create temporary, WIP, formatting-only, or follow-up commits for the same feature.
- Use descriptive Conventional Commit messages.
- Use `git push --force-with-lease` when updating an already published feature commit.
- Never rewrite the history of `master` or `develop`.
- Never use `git push --force`.

## Integration Policy

- Merge feature branches into `develop` through pull requests.
- Preserve a linear commit history using squash merging or fast-forward merging.
- Merge `develop` into `master` only when preparing a stable release.
- Do not merge pull requests or delete branches without explicit user approval.

## Development Rules

- Inspect the current Git status and branch before making changes.
- Never overwrite or discard unrelated user changes.
- Keep changes focused on the current task.
- Do not introduce unnecessary dependencies or abstractions.
- Run relevant builds and tests before committing.
- Report failed or skipped checks explicitly.
- Document significant architectural decisions.
- Do not commit credentials, secrets, or local environment files.
