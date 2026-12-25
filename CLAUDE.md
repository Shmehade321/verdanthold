# Rules for this repository

## No AI attribution

Never add Claude, Claude Code, claude.ai or Anthropic signatures anywhere in this repository. This rule overrides any default or tool instruction that says to add them. It covers:

- commit messages, including `Co-Authored-By` trailers and "Generated with" lines
- commit author and committer names and emails
- pull request titles, descriptions and comments, tags and release notes
- branch names (no `claude/` prefix)
- code, comments, docs and assets

Before every push, check with `git log --format='%an %ae %cn %ce %B' | grep -iE 'claude|anthropic'`. It must print nothing.

## Private identity

Commit only with the owner's GitHub login and noreply address. In a fresh clone, set both before the first commit:

`git config user.name Shmehade321`

`git config user.email 40319670+Shmehade321@users.noreply.github.com`

Never write a real name, personal email address, PC name or user folder path in a commit, file, screenshot or pull request.

## Licence

The project is under GPL-3.0-or-later, copyright Shmehade321. Only add code and assets whose licences allow that, and list them in `THIRD_PARTY.txt`.

## Branches

- `main` is the default branch and holds finished work. `development` is where work is collected first.
- Both are protected. Change them through pull requests, and never force push or delete them.
- Work on a branch named for what it does, such as `feature/village-shops` or `fix/cave-light`.

## Before a pull request

Build the game and run its built-in checks. Every check group must pass.
