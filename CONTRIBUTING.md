# Contributing

Thanks for taking the time to contribute to **ReelRoom**.

## Getting started

- Clone the repository.
- Open `ReelRoom.slnx` in Visual Studio.
- Restore dependencies and build the solution from the root:
  - `dotnet restore`
  - `dotnet build`

## Local workflow

- Keep changes focused and small.
- Use existing project structure and naming style.
- If you touch UI, keep components responsive and test on desktop + mobile.
- Run tests before opening a PR:
  - `dotnet test`
- Run a local instance:
  - `dotnet run --project ReelRoom --launch-profile http`

## PR checklist

- Describe what changed and why.
- Include any migration or configuration changes.
- Confirm there are no tracked deployment artifacts (publish profiles, local dependency metadata, `Sequential Prompts.md`, secrets, or local environment files).
- Include screenshots for UI changes when possible.

## Security

- Do not add secrets, API keys, connection strings, or credentials to the repository.
- Use ASP.NET Core user secrets or environment variables for local development.
