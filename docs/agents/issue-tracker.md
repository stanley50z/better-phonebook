# GitHub Issues

Track requests and specs in [Better Phonebook issues](https://github.com/stanley50z/better-phonebook/issues). Run the [GitHub CLI](https://cli.github.com/) inside this repository to resolve `origin`.

| Task | Command |
| --- | --- |
| Create an issue | `gh issue create --title "..." --body-file <path>` |
| Read a ticket | `gh issue view <number> --comments` |
| List issues | `gh issue list --state open --json number,title,body,labels,comments` |
| Comment | `gh issue comment <number> --body "..."` |
| Change labels | `gh issue edit <number> --add-label "..." --remove-label "..."` |
| Close with a reason | `gh issue close <number> --comment "..."` |

Use `--label` or `--state` to filter the list. See [triage labels](triage-labels.md).

## Pull requests as a triage surface

**PRs as a request surface: no.**

Issues and pull requests share numbers. Check `gh pr view <number>` when a reference is ambiguous.

## Wayfinding

Use an issue labeled `wayfinder:map` for notes, decisions and open questions. Link child issues as sub-issues or include them in the map's task list. Each child points back to its map and uses a `wayfinder:<type>` label for research, prototyping, grilling or implementation.

Record blockers with issue dependency links or a `Blocked by` line listing the issues. Take the first unassigned open child in map order whose blockers have all closed. Assign it to the developer doing the work. On completion, comment with the result, close the issue and link the outcome from the map.
