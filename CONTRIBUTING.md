# Contributing to NexaMart POS

Thanks for helping improve the project. This is a small academic Windows Forms application; contributions should keep it easy to build and easy to mark.

## Ways to contribute

- Report a bug or usability problem with clear reproduction steps and a screenshot.
- Improve validation, error messages or accessibility.
- Add a useful report query or a keyboard shortcut.
- Refactor duplicated UI setup into `Theme.cs` helpers.
- Update the README diagrams when the UI or schema changes.

## Getting set up

1. Fork the repository and clone your fork.
2. Install the .NET 10 SDK with the Windows Desktop workload.
3. Run `dotnet build`, then `dotnet run`.
4. Create a branch: `git checkout -b feature/short-name` or `fix/short-name`.

## Code style

- C# conventions: PascalCase for types and methods, camelCase for locals and private fields with a leading underscore.
- Use `Theme` colours, fonts and control helpers instead of hard-coded styling.
- Use parameterised SQLite commands only — never concatenate user input into SQL.
- All multi-step database writes must share one `SqliteTransaction` with a rollback path.
- Keep each child form responsible for its own UI layout; add shared helpers to `Theme.cs`.
- Do not commit generated files: `bin/`, `obj/`, `publish/`, `Data/*.db` or the release ZIP.

## Commits and pull requests

- Write concise commit messages in the imperative mood, e.g. `Add low-stock filter to products view`.
- One logical change per pull request.
- In the PR description, explain the problem, the decision you made and how you verified it.
- Include before/after screenshots for visible UI changes.
- Make sure `dotnet build` succeeds with no warnings before requesting review.

## Reporting bugs

Open an issue with: the exact steps, expected result, actual result, Windows/.NET version and any error dialog text. Do not attach database files containing personal data.

## Code of conduct

Be respectful and constructive. Assume good intent, give specific feedback and keep discussions on the project.
