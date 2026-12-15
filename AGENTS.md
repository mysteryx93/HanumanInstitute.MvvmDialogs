# MvvmDialogs

- In `samples/`, put reusable controls and attached-property helpers in
  `Controls/`. Link shared controls as individual files under the consuming
  project's `Controls/` when they belong with its local controls. Keep sample
  classes and records unsealed.
- Check consumer behavior against the README and linked guides in `docs/`.
  Preserve documented usage when refactoring `src/MvvmDialogs/`.
- `src/MvvmDialogs.WinUI/` serves both WinUI and Uno. Check which files the
  target compiles. A portable Uno run cannot verify Windows App SDK behavior.
- Linux and Windows can share this checkout. Build the selected test target
  on the current host before running its assembly from `bin/`.
- Run `dotnet msbuild src/Test.proj` for library units. Add `-t:Integration`
  for integration tests.
