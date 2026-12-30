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

## ✅ Do

Run `make format-check` before the build and tests in [GitHub Actions](../.github/workflows/ci.yml). Let a failed check stop the job.

```yaml
- name: Check formatting
  run: make format-check
- run: make test
```

## ❌ Avoid

```yaml
- run: make format-check
  continue-on-error: true
- run: make test
```

Ignoring the exit code can leave CI green when formatting fails.
