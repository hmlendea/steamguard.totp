[![Donate](https://img.shields.io/badge/-%E2%99%A5%20Donate-%23ff69b4)](https://hmlendea.go.ro/fund.html)
[![Latest Release](https://img.shields.io/github/v/release/hmlendea/steamguard.totp)](https://github.com/hmlendea/steamguard.totp/releases/latest)
[![Build Status](https://github.com/hmlendea/steamguard.totp/actions/workflows/dotnet.yml/badge.svg)](https://github.com/hmlendea/steamguard.totp/actions/workflows/dotnet.yml)
[![Security Scan](https://github.com/hmlendea/steamguard.totp/actions/workflows/security.yml/badge.svg)](https://github.com/hmlendea/steamguard.totp/actions/workflows/security.yml)
[![NuGet](https://img.shields.io/nuget/v/SteamGuard.TOTP)](https://nuget.org/packages/SteamGuard.TOTP)
[![License](https://img.shields.io/github/license/hmlendea/steamguard.totp)](https://github.com/hmlendea/steamguard.totp/blob/master/LICENSE)

# SteamGuard.TOTP

A lightweight .NET library for generating Steam Guard authentication codes from a Steam shared secret (Base32 TOTP key).

## 📑 Table of Contents

- [Capabilities](#capabilities)
- [Usage](#usage)
  - [Examples](#examples)
- [Compatibility](#compatibility)
- [Installation](#installation)
  - [Package Manager Installation](#package-manager-installation)
- [Configuration](#configuration)
- [Privacy and Data](#privacy-and-data)
- [Development](#development)
  - [Requirements](#requirements)
  - [Setup](#setup)
  - [Build](#build)
  - [Test](#test)
  - [Continuous Integration](#continuous-integration)
  - [Release](#release)
  - [Dependencies](#dependencies)
- [GitHub Actions](#github-actions)
- [Project Structure](#project-structure)
  - [Projects and Packages](#projects-and-packages)
  - [Directories](#directories)
- [Architecture](#architecture)
- [Documentation](#documentation)
- [API Reference](#api-reference)
- [FAQ](#faq)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [Code of Conduct](#code-of-conduct)
- [Related Projects](#related-projects)
- [Security](#security)
- [Support](#support)
- [Project Engagement](#project-engagement)
- [License](#license)

## ✨ Capabilities

- Generates 5-character Steam Guard authentication codes.
- Uses the Steam-compatible character set `23456789BCDFGHJKMNPQRTVWXY`.
- Exposes a small, interface-based API surface.
- Supports dependency injection for deterministic testing through `ITimeStepProvider`.

## 🚀 Usage

```csharp
using SteamGuard.TOTP;

ISteamGuard steamGuard = new SteamGuard();
string sharedSecret = "JBSWY3DPEHPK3PXP"; // Example Base32 secret

string code = steamGuard.GenerateAuthenticationCode(sharedSecret);
Console.WriteLine(code); // e.g. "D57RM"
```

The `ITimeStepProvider` abstraction allows a custom time source to be supplied for reproducible output:

```csharp
using SteamGuard.TOTP;

public sealed class FixedTimeStepProvider : ITimeStepProvider
{
	private readonly long timeStep;

	public FixedTimeStepProvider(long timeStep)
	{
		this.timeStep = timeStep;
	}

	public long GetCurrentTimeStep() => timeStep;
}

ISteamGuard steamGuard = new SteamGuard(new FixedTimeStepProvider(613));
string code = steamGuard.GenerateAuthenticationCode("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3");
// code == "D57RM"
```

### Examples

- `ISteamGuard` — the public contract for code generation. `SteamGuard` provides the default system-based time-step provider and an overload accepting a custom `ITimeStepProvider`.
- `ITimeStepProvider` — the time abstraction that returns the current time step, used to make code generation deterministic in tests.

`totpKey` must be a non-blank Base32 secret. Null and blank values throw `ArgumentNullException` or `ArgumentException`; characters outside the Base32 alphabet throw `FormatException`. Lowercase keys are normalised to uppercase.

## 📦 Installation

[![Obtain it from NuGet](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/nuget.png)](https://nuget.org/packages/SteamGuard.TOTP)

[![Obtain it from GitHub](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/github.png)](https://github.com/hmlendea/steamguard.totp/releases)

### Package Manager Installation

```bash
dotnet add package SteamGuard.TOTP
```

Or, via the `Package Manager Console`:
```powershell
Install-Package SteamGuard.TOTP
```

## ⚙️ Configuration

SteamGuard.TOTP has no configuration files, environment variables, command-line options, network ports, or external runtime settings. The public configuration surface is the `ITimeStepProvider` dependency supplied to `SteamGuard`.

## 🧩 Compatibility

| Component | Supported Versions | Notes |
|-----------|--------------------|-------|
| .NET | `net10.0` | The library targets `net10.0`. |

## 🛡️ Privacy and Data

SteamGuard.TOTP is a local computation library that performs no network access, telemetry, or persistent storage.

For the detailed description of how the application handles privacy and personal data, see the [Privacy Statement](./PRIVACY.md).

| Data | Purpose | Storage | Retention | Optional |
|------|---------|---------|-----------|----------|
| Base32 TOTP secret | Generate a Steam Guard authentication code | Managed memory in the consuming process | During code generation only | Yes |

## 🛠️ Development

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Setup

Clone the repository and restore the dependencies from the repository root:

```bash
git clone https://github.com/hmlendea/steamguard.totp.git
cd steamguard.totp
dotnet restore
```

### Build

```bash
dotnet build
```

### Test

```bash
dotnet test
```

### Continuous Integration

The `.github/workflows/dotnet.yml` workflow restores, builds, and tests the solution on pushes and pull requests to `master`. Reproduce it locally with `dotnet restore`, `dotnet build`, and `dotnet test`.

### Release

Create a GitHub release to trigger the repository's release workflows. The workflows derive the package version from the release tag, pack `SteamGuard.TOTP`, upload the package to the GitHub release, append its SHA256 checksum to the release notes, and publish the package to NuGet.org using trusted publishing.

### Dependencies

| Package | Version | Scope | Purpose |
|---------|---------|-------|---------|
| `NuciExtensions` | `6.0.3` | Runtime | Provides elapsed Unix time calculation for the default time-step provider. |

## ⚙️ GitHub Actions

| Workflow | Purpose | What it does |
|----------|---------|--------------|
| [ .NET ](https://github.com/hmlendea/steamguard.totp/blob/master/.github/workflows/dotnet.yml) | Continuous integration | Restores, builds, and tests the solution on pushes and pull requests to `master`. |
| [ GitHub Release ](https://github.com/hmlendea/steamguard.totp/blob/master/.github/workflows/github-release.yml) | Release publication | Packs the NuGet package when a release is published, uploads it to the GitHub Release, and appends its SHA256 checksum to the release notes. |
| [ NuGet.org Release ](https://github.com/hmlendea/steamguard.totp/blob/master/.github/workflows/nuget-release.yml) | NuGet publication | Packs the NuGet package when a release is published and pushes it to NuGet.org using trusted publishing. |
| [ Security ](https://github.com/hmlendea/steamguard.totp/blob/master/.github/workflows/security.yml) | Security scanning | Restores the solution, checks for vulnerable packages, and runs CodeQL analysis on pushes and pull requests to `master` and on a weekly schedule. |

## 🗂️ Project Structure

### Projects and Packages

| Project | Type | Purpose |
|---------|------|---------|
| `SteamGuard.TOTP` | Class library | Generates Steam Guard codes from a Base32 shared secret. |
| `SteamGuard.TOTP.UnitTests` | Test project | Unit tests for code generation and input behaviour. |
| `SteamGuard.TOTP.IntegrationTests` | Test project | End-to-end scenario, edge-case, and reference-agreement tests. |
| `SteamGuard.TOTP.ArchitectureTests` | Test project | Architecture and fitness tests for dependency, naming, and convention rules. |

### Directories

| Directory | Purpose |
|-----------|---------|
| `SteamGuard.TOTP/` | Main library project. |
| `SteamGuard.TOTP.UnitTests/` | Unit test project. |
| `SteamGuard.TOTP.IntegrationTests/` | Integration test project. |
| `SteamGuard.TOTP.ArchitectureTests/` | Architecture and fitness test project. |
| `docs/` | Extended documentation. |

## 🏗️ Architecture

SteamGuard.TOTP is a single-assembly .NET library whose public surface is defined by two interfaces, with a concrete code generator and a swappable time-step provider behind them.

See the [Architecture Documentation](./ARCHITECTURE.md) for the system context, principal components, runtime processes, ownership boundaries, dependencies, constraints, and extension points.

## 📚 Documentation

| Resource | Description |
|----------|-------------|
| [Documentation index](./docs/INDEX.md) | Navigation for the API reference, architecture, behaviours, execution flows, testing, and operations. |
| [Quick start](./docs/quick-start.md) | Installation and first code-generation example. |
| [API reference](./docs/api-reference/INDEX.md) | Public types, members, inputs, outputs, and exceptions. |
| [Testing](./docs/testing.md) | Unit, integration, and architecture test strategy. |

## 🌐 API Reference

The public API is documented in the [API reference](./docs/api-reference/INDEX.md), including interfaces, members, inputs, outputs, and exceptions.

## ❓ FAQ

See the [FAQ](./docs/faq.md) for responses to frequently raised inquiries.

## 🩺 Troubleshooting

See [Troubleshooting Guide](./docs/troubleshooting.md) for diagnostic procedures and resolutions to recurring problems.

## 🤝 Contributing

You are welcome to submit any suggestion, feedback, or modification to this project.

When doing so, please:
- Maintain cross-platform compatibility
- Preserve the existing public contract unless a breaking change is intentional
- Submit focused pull requests that conform to the existing code style
- Maintain your branch synchronised with `master`
- Revise the documentation when functionality changes
- Properly test all modifications, including edge cases and error conditions
- Include tests for additional or modified functionality
- Raise a new [issue](https://github.com/hmlendea/steamguard.totp/issues) for problems or suggestions

See the [Contributing Guidelines](./CONTRIBUTING.md) for details on how to report issues, suggest enhancements, and submit changes.

## 📜 Code of Conduct

See the [Code of Conduct](./CODE_OF_CONDUCT.md) for the standards of conduct expected in all project spaces.

## 🔗 Related Projects

- [steam-totp](https://github.com/hmlendea/steam-totp): Command-line application for generating Steam Guard codes.

## 🔒 Security

SteamGuard.TOTP is a local computation library with no network access, telemetry, or persistent storage.

For information on reporting security vulnerabilities, see the [Security Policy](./SECURITY.md).

## 💬 Support

For support, please [open an issue](https://github.com/hmlendea/steamguard.totp/issues).

## 💝 Project Engagement

Discovered a problem with SteamGuard.TOTP or have a suggestion for it? [Open an issue](https://github.com/hmlendea/steamguard.totp/issues)!

If you find this project useful, consider [funding it](https://hmlendea.go.ro/fund.html) or starring ⭐️ it on GitHub!

[![Donate](https://raw.githubusercontent.com/hmlendea/readme-assets/master/donate_generic.png)](https://hmlendea.go.ro/fund.html)

## 📄 License

This project is being distributed under the `GNU General Public License v3.0 or later`.
See [LICENSE](./LICENSE) for additional information.
