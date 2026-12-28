# Contributing

Bug reports, translations and pull requests are welcome.

**A bug:** tell what you did, what happened and your version of Windows. If the app crashed, attach
`%LocalAppData%\Sleeplipse\error.log` after looking through it.

**A translation:** every language is one file in `src/Sleeplipse/Localization/Languages`. Texts have to be short,
because the window is small. The tests check that nothing is missing or cut off.

**Code:**

1. Read [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).
2. For anything bigger than a fix, open an issue first.
3. Run the tests: `dotnet test tests/Sleeplipse.Tests`, and on Windows also `dotnet test tests/Sleeplipse.UiTests`.
4. Code, comments and documentation are in English. Warnings are errors, so the build tells you about the style.
