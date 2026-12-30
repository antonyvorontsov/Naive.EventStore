# Formatting, linting and CI

Use the repository's [EditorConfig](../.editorconfig) for shared style and [build properties](../Directory.Build.props) for compiler settings. Keep package versions in [Directory.Packages.props](../Directory.Packages.props). Ignore personal IDE settings such as `.vscode/settings.json`.

| Check | How it runs |
| --- | --- |
| Whitespace, braces, file-scoped namespaces, import placement | `dotnet format` and SDK style diagnostics IDE0055, IDE0011, IDE0161 and IDE0065 |
| Namespace and folder alignment, interface naming | IDE0130 and IDE1006 |
| Null checks | IDE0041 for supported comparisons. Review direct equality checks manually. |
| Cancellation token position and forwarding | CA1068 and CA2016 where the SDK recognizes the signature or call |
| 120-column wrapping | ReSharper settings and review. `dotnet format` does not apply ReSharper wrapping settings. |
| File boundaries, test scenarios, layer ownership, transaction semantics | Review and behavior tests |

Use `make format` to apply fixes and inspect the diff. `make format-check` checks without editing source files. `make lint` runs the format check and Release build locally. Treat build warnings as errors locally and in CI.

Run [CI](../.github/workflows/ci.yml) on pull requests and pushes to `master`. A push to a feature branch with an open pull request should trigger only the pull request workflow.

## ✅ Do

Run `make format-check` in a separate `format` job. Require it to succeed before allocating a runner for the build and tests.

```yaml
test:
  needs: format
  runs-on: ubuntu-latest
  steps:
    # Check out the repository and install both SDKs first.
    - run: make test
```

## ❌ Avoid

```yaml
on: [push, pull_request]
```

Unfiltered pushes can trigger a second run for the same pull request update. Keep the formatting check mandatory and avoid `continue-on-error`.
