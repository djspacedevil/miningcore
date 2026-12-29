# Repository Guidelines

## Project Structure

Open `src/Miningcore.sln` for the .NET 10 solution. The pool server starts in `src/Miningcore/Program.cs`. Within that project, `Blockchain/` groups coin families, `Stratum/` handles miner connections, and `Payments/` and `Persistence/` handle payouts and storage.

Native hashing libraries live in `src/Native/` and their C# bindings in `src/Miningcore/Native/`. Find coin definitions in `src/Miningcore/coins.json`, the configuration schema in `src/Miningcore/config.schema.json`, and sample pool configurations in `examples/`.

## Build, Test, and Run

Install the .NET 10 SDK and the native dependencies listed in the build script for your platform. Run these commands from the repository root in order.

- `dotnet restore src` downloads solution dependencies.
- `dotnet build --no-restore src` builds the server and tests.
- `dotnet test --no-build src` runs the full test suite.
- `dotnet publish src/Miningcore -c Release -o build` creates a release build.

For a local pool, adapt a sample such as `examples/litecoin_pool.json` and save it as `build/config.json`. Configure the coin daemon and follow the PostgreSQL setup in `README.md`. Keep credentials out of Git. Start the server with `cd build` followed by `dotnet Miningcore.dll -c config.json`.

## Coding Style

Follow `src/.editorconfig` and the shared ReSharper settings in `src/Miningcore.sln.DotSettings`. Use four spaces for C#, LF endings, and a final newline. Use tabs in Makefiles. Match existing C# conventions with file-scoped namespaces, PascalCase types and methods, camelCase locals, and control statements like `if(condition)`.

## Testing Guidelines

Mirror the affected module under `src/Miningcore.Tests/`. Use xUnit and name classes after the subject, as in `BitcoinJobTests`. Give each test a descriptive name such as `Process_Valid_Block`. Run that class with `dotnet test src --filter FullyQualifiedName~BitcoinJobTests`. Add regression tests for fixes. CI sets no minimum coverage percentage.

## Commits and Pull Requests

Use a short imperative subject naming the affected component or coin, such as `Fix XEL payment transaction fees`. Base pull requests on `dev` as specified in the README. Describe the behavior change, link related issues, report test results, and flag any configuration or database changes.
