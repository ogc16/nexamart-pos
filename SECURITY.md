# Security Policy

## Supported versions

| Version | Supported |
| --- | --- |
| 1.0.x | Yes |
| < 1.0 | No |

## Reporting a vulnerability

Please **do not** open a public issue for a security problem. Report it privately using GitHub's **Security → Report a vulnerability** form on this repository, or contact the maintainer directly through GitHub.

Include:

- a description of the issue and its impact,
- the version or commit affected,
- steps to reproduce,
- any suggested mitigation.

You should receive an acknowledgement within 7 days and a status update within 30 days. If the report is accepted, we will coordinate a fix and credit you unless you prefer to remain anonymous.

## Scope and notes

- The application is a local desktop demo. It stores data in a SQLite file next to the executable and does not require network access.
- All SQL uses parameters; the schema enforces foreign keys and non-negative stock. Avoid changes that reintroduce string-concatenated SQL.
- The release executable is unsigned. Only run installers or executables obtained from this repository's Releases page, and verify the publisher before use on shared machines.
- Never commit database files containing real customer details, passwords or API keys.
