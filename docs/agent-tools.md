# Tools agents use

## Recommended

### Before updating an external skill pin

1. For a skill pinned to a commit, such as a pstack skill, start a separate session to read the diff between the pinned commit and the proposed commit.
2. Check whether the instructions change meaning. Review any changes to permissions, what data the skill sends outside the system and where it sends it. Check whether the way you fetch the skill changes.
3. Briefly record the findings for each check. Update the pin in this document only after you have read the diff and recorded the findings.

### External pstack skills

This repository does not bundle any pstack skills, including [poteto-mode](https://github.com/backnotprop/pstack/blob/94ebba6275c36a116d99b2057deb94ae8123bcd4/skills/poteto-mode/SKILL.md). At the start of every task that uses one, fetch [backnotprop/pstack](https://github.com/backnotprop/pstack/tree/94ebba6275c36a116d99b2057deb94ae8123bcd4/skills) into a separate directory and check out commit `94ebba6275c36a116d99b2057deb94ae8123bcd4`. Read the applicable `skills/<name>/SKILL.md` files there. The repository owner decides when to change the pinned commit.

- Task planning and review: `poteto-mode`, `architect`, `arena`, `interrogate`, `blast-radius`.
- Understanding and refining requests: `how`, `why`, `in-your-own-words`, `reframe`, `sharpen`.
- Writing and maintaining verification steps: `create-verification-skill`, `maintain-verification-skill`.
- Editing prose: `unslop`.

### Principles for poteto-mode

Read each applicable `skills/<name>/SKILL.md` in full from that checkout. Use the `benchmark-checklist` skill from the same checkout when checking performance measurements.

- `principle-attack-the-premise`
- `principle-boundary-discipline`
- `principle-build-the-lever`
- `principle-encode-lessons-in-structure`
- `principle-exhaust-the-design-space`
- `principle-experience-first`
- `principle-explain-the-number`
- `principle-fix-root-causes`
- `principle-foundational-thinking`
- `principle-guard-the-context-window`
- `principle-laziness-protocol`
- `principle-make-operations-idempotent`
- `principle-migrate-callers-then-delete-legacy-apis`
- `principle-minimize-reader-load`
- `principle-model-the-domain`
- `principle-never-block-on-the-human`
- `principle-outcome-oriented-execution`
- `principle-prove-it-works`
- `principle-redesign-from-first-principles`
- `principle-separate-before-serializing-shared-state`
- `principle-sequence-verifiable-units`
- `principle-subtract-before-you-add`
- `principle-test-behavior-not-implementation`
- `principle-type-system-discipline`

### Other skills that poteto-mode can call

Use the following skills from the same pstack checkout when a playbook calls for them.

- Planning, implementation and review: `figure-it-out`, `swarm`, `tdd`, `no-comments`, `typescript-best-practices`.
- Writing and reporting: `technical-writing`, `show-me-your-work`, `ketchup`.
- Setup and optional formal verification: `setup-pstack`, `create-formal-verification-skill`, `maintain-formal-verification-skill`.

The [poteto-mode guide](https://github.com/backnotprop/pstack/blob/94ebba6275c36a116d99b2057deb94ae8123bcd4/skills/poteto-mode/SKILL.md) also describes optional tools for specific hosts. These reference versions identify where to get them. The guide gives alternatives when they are absent.

- Cursor Team Kit 1.2.0 provides `deslop`, `control-ui` and `control-cli`. Open the [cursor/plugins snapshot](https://github.com/cursor/plugins/tree/ddb8f8d2a0ba1b73f23431b5f03c80a3dfc6a108/cursor-team-kit) and load the `cursor-team-kit` plugin from that checkout.
- For [skill authoring](https://github.com/backnotprop/pstack/blob/94ebba6275c36a116d99b2057deb94ae8123bcd4/skills/poteto-mode/playbooks/authoring-a-skill.md), copy the linked [Anthropic skill-creator directory at `c82f95b`](https://github.com/anthropics/skills/tree/c82f95bc9d46711013adb11f692bcd915f559ce0/skills/skill-creator) into your agent's skills directory. Cursor also has a built-in `create-skill` command.

### yomiyasu for revising Japanese text

- Get [nanaism/yomiyasu 3.3.0](https://github.com/nanaism/yomiyasu/tree/ddf365b5d5b36a7aa4ffab798dce1b694dbb1afd/skills/yomiyasu) (published `2026-11-22`, commit `ddf365b5d5b36a7aa4ffab798dce1b694dbb1afd`). Copy the linked `skills/yomiyasu` directory, including its supporting files, into your agent's skills directory.
- What it does: revises Japanese prose for readability and clarity while preserving meaning and conditions.
- When to use it: before posting Japanese pull request or issue descriptions, and before publishing user-facing Japanese documentation in this repository.

### touten-gate and breaks-gate for Japanese prose checks

- What they do: count places in Japanese text that are worth a second look without editing the text. `touten-gate` lists sentences with three or more commas (`、`). `breaks-gate` lists paragraphs over 250 characters or with four or more sentences, sentences over 120 characters, and stretches over 1,200 characters without a heading.
- When to use them: on Japanese pull request or issue descriptions and user-facing Japanese documentation, after revising with `yomiyasu` and before posting or publishing.
- How to read the results: fix findings before posting, or explain in the final report why a finding was kept (for example, commas between listed items or inside parentheses). Both scripts exit with `1` when they report any finding. That exit code does not mean the script failed.
- Version: neither tool is published or has a version number. A maintainer provides the files, and this document identifies them by SHA-256. Verify the SHA-256 of each file against the table before running it. When a file changes, read the diff and update its hash here in a pull request.

| File | SHA-256 |
| --- | --- |
| `touten-gate/SKILL.md` | `dd3f6e80aa67594d4295dbadc4e4f41e94dd8b09d3e7cabeefaa5fd98e9d109b` |
| `touten-gate/scripts/touten_check.py` | `3106dba1f296657411762eb6f87d5adf6dd59c65a1db0602fecb159e55dd3574` |
| `breaks-gate/SKILL.md` | `eb87733b66a5833c8a587111394041fa382fe3dde47745718935350874598ac2` |
| `breaks-gate/scripts/breaks_check.py` | `107b791b3f4e6cca828e018bac57afaf2a35f47f1f75270ee10784a67432881d` |

## Repository tools and skills

- [release](../skills/release/SKILL.md) covers the package bump, tag and GitHub release, manual VPM listing dispatch and public download checks. The agent discovery directories link to `skills/`.
- Review [mise.toml](../mise.toml), then run `mise trust`, `mise install` and `mise run check` from the repository root. Use a full clone for the same history coverage as CI. Keep the hk package reference in [hk.pkl](../hk.pkl) aligned with the mise pin.
- Run individual tasks with `mise run check:workflows` (actionlint with ShellCheck), `check:shell` (tracked shell scripts), `check:hooks` (hk validation), `check:secrets` (gitleaks on HEAD and its ancestors) or `check:vulns` (OSV queries for GitHub Actions and supported dependency files). OSV-Scanner does not resolve Unity VPM version ranges.
- To install hooks in this clone, activate mise in your shell and run `mise run setup:hooks`. Gitleaks reads staged changes. ShellCheck and actionlint read the working copies of changed files. Cocogitto checks the commit message. To test without installing, run `mise exec -- hk run pre-commit --all` (gitleaks still reads the index).
- On Linux, `mise run check:meta` checks the shipped and development UPM packages for missing or dangling metadata without autofix. `mise run check:dotnet` prints the active SDK version. It does not build Unity assemblies.
- `mise run check:vpm` needs Bash, jq and network access to VRChat and bd_ package repositories and downloads. It resolves the shipped manifest's VPM ranges with vrc-get in a temporary Linux project, checks that every direct dependency is locked and removes the project and isolated settings on exit. The resolved versions can change as packages are published. The development project keeps its own fixed versions. All three tasks run as part of `mise run check`.
