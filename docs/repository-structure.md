# Repository Structure

## Source Tree Layout

```
steamguard.totp/
├── .github/
│   └── workflows/
│       ├── dotnet.yml              # CI build and test pipeline
│       ├── github-release.yml      # Release package publication
│       └── nuget-release.yml       # NuGet.org package publication
├── docs/                           # Documentation (this directory)
│   ├── api-reference/
│   ├── behaviour/
│   ├── components/
│   ├── flows/
│   ├── INDEX.md
│   └── ... (other docs)
├── SteamGuard.TOTP/                # Main library project
│   ├── ISteamGuard.cs              # Public interface
│   ├── ITimeStepProvider.cs        # Time abstraction interface
│   ├── SteamGuard.cs               # Core implementation
│   ├── TimeStepProvider.cs         # Default time provider
│   ├── SteamGuard.TOTP.csproj      # Project file
│   ├── bin/                        # Build output (gitignored)
│   └── obj/                        # Build intermediates (gitignored)
├── SteamGuard.TOTP.UnitTests/      # Unit test project
│   ├── SteamGuardTests.cs          # Test cases
│   ├── SteamGuard.TOTP.UnitTests.csproj
│   ├── Utils/
│   │   └── FixedTimeStepProvider.cs # Test double
│   ├── bin/                        # Build output (gitignored)
│   └── obj/                        # Build intermediates (gitignored)
├── SteamGuard.TOTP.IntegrationTests/ # End-to-end scenario and edge-case tests
│   ├── SteamGuard.TOTP.IntegrationTests.csproj
│   ├── SteamGuardBulkLoadTests.cs
│   ├── SteamGuardConstructionTests.cs
│   ├── SteamGuardCultureTests.cs
│   ├── SteamGuardEncodingTests.cs
│   ├── SteamGuardInputValidationTests.cs
│   ├── SteamGuardKnownVectorTests.cs
│   ├── SteamGuardRandomisedAgreementTests.cs
│   ├── SteamGuardReferenceAgreementTests.cs
│   ├── SteamGuardScenarioTests.cs
│   ├── SteamGuardStatelessnessTests.cs
│   ├── SteamGuardTimeStepIntegrationTests.cs
│   ├── ReferenceSteamCodeTests.cs
│   ├── TimeSteps/
│   │   ├── FixedTimeStepProvider.cs         # Test double
│   │   ├── RecordingTimeStepProvider.cs     # Call-recording decorator
│   │   ├── SequencedTimeStepProvider.cs     # Ordered value sequence
│   │   ├── ThrowingTimeStepProvider.cs      # Failure injection
│   │   ├── ReferenceSteamCode.cs            # Independent oracle
│   │   ├── TimeStepProviderTests.cs
│   │   └── TimeStepSequenceTests.cs
│   ├── bin/                        # Build output (gitignored)
│   └── obj/                        # Build intermediates (gitignored)
├── SteamGuard.TOTP.ArchitectureTests/ # Architecture and fitness tests
│   ├── ArchitectureResources.cs    # Embedded source and project access
│   ├── EmbeddedSources.cs          # Production and test source helpers
│   ├── ProductionArchitecture.cs   # Loaded production assembly and model
│   ├── CodingConventionTests.cs    # Coding and formatting conventions
│   ├── DependencyTests.cs          # Dependency direction and isolation
│   ├── InterfaceConventionTests.cs # Interface naming and implementation rules
│   ├── NamespaceAndUsingConventionTests.cs # Namespace and using conventions
│   ├── ProductionIsolationTests.cs # Test dependencies and InternalsVisibleTo
│   ├── ProjectConventionTests.cs   # Project and solution conventions
│   ├── PublicContractTests.cs      # Public API surface
│   ├── SourceFileConventionTests.cs # One type per file and filename matching
│   ├── TestSourceConventionTests.cs # Unit-test source conventions
│   ├── SteamGuard.TOTP.ArchitectureTests.csproj
│   ├── bin/                        # Build output (gitignored)
│   └── obj/                        # Build intermediates (gitignored)
├── SteamGuard.TOTP.slnx            # Solution file
├── ARCHITECTURE.md                 # Root architecture doc
├── CONTRIBUTING.md                 # Contribution guidelines
├── LICENSE                         # GPL-3.0-or-later
├── PRIVACY.md                      # Privacy policy
├── README.md                       # Project overview
├── SECURITY.md                     # Security policy
└── .gitignore                      # Git ignore rules
```

## Module Organisation

### SteamGuard.TOTP (Library)

| File | Purpose | Public/Internal |
|------|---------|-----------------|
| `ISteamGuard.cs` | Public contract for code generation | Public |
| `ITimeStepProvider.cs` | Time abstraction for testability | Public |
| `SteamGuard.cs` | TOTP algorithm implementation | Internal (concrete) |
| `TimeStepProvider.cs` | Default time-step implementation | Internal (concrete) |
| `SteamGuard.TOTP.csproj` | Project configuration, dependencies | Build |

**Namespace:** `SteamGuard.TOTP`

### SteamGuard.TOTP.UnitTests (Tests)

| File | Purpose |
|------|---------|
| `SteamGuardTests.cs` | NUnit test cases with Moq |
| `Utils/FixedTimeStepProvider.cs` | Deterministic test double |
| `SteamGuard.TOTP.UnitTests.csproj` | Test project config, references |

**Namespace:** `SteamGuard.TOTP.UnitTests`

### SteamGuard.TOTP.ArchitectureTests (Tests)

| File | Purpose |
|------|---------|
| `DependencyTests.cs` | ArchUnitNET dependency direction and forbidden-framework rules |
| `PublicContractTests.cs` | Public API surface and documented signatures |
| `ProductionIsolationTests.cs` | Test-dependency and `InternalsVisibleTo` isolation |
| `ProjectConventionTests.cs` | Project, package, and solution conventions |
| `SourceFileConventionTests.cs` | One type per file and filename matching |
| `NamespaceAndUsingConventionTests.cs` | Namespace, folder, and using conventions |
| `InterfaceConventionTests.cs` | Interface naming and colocated contracts |
| `CodingConventionTests.cs` | Coding, accessibility, and parameter conventions |
| `TestSourceConventionTests.cs` | Fixture naming, assertions, and reflection limits |
| `ArchitectureResources.cs`, `EmbeddedSources.cs`, `ProductionArchitecture.cs` | Embedded source access and loaded architecture |

**Namespace:** `SteamGuard.TOTP.ArchitectureTests`

## Project Configuration

### SteamGuard.TOTP.csproj

```xml
<TargetFramework>net10.0</TargetFramework>
<RootNamespace>SteamGuard.TOTP</RootNamespace>
<Version>1.1.3</Version>
<PackageLicenseExpression>GPL-3.0-or-later</PackageLicenseExpression>
<RepositoryUrl>https://github.com/hmlendea/steamguard.totp</RepositoryUrl>
```

**Dependencies:**
- `NuciExtensions` 6.0.4 (for `DateTimeExtensions.GetElapsedUnixTime`)

### SteamGuard.TOTP.UnitTests.csproj

```xml
<TargetFramework>net10.0</TargetFramework>
<IsPackable>false</IsPackable>
```

**Dependencies:**
- `Microsoft.NET.Test.Sdk` 18.13.0
- `Moq` 4.21.0
- `NUnit` 5.0.0
- `NUnit3TestAdapter` 6.4.0
- Project reference to `SteamGuard.TOTP`

## Build Output

- **NuGet package:** `SteamGuard.TOTP.{version}.nupkg` (from `dotnet pack`)
- **Assembly:** `SteamGuard.TOTP.dll`
- **Target:** `net10.0`

## CI/CD Pipeline

`.github/workflows/dotnet.yml`:
- Triggers: push to `master`, PR to `master`
- Jobs: Restore → Build → Test
- Runner: `ubuntu-latest`
- .NET version: derived from the `TargetFramework` of `SteamGuard.TOTP/SteamGuard.TOTP.csproj`

`.github/workflows/github-release.yml`:
- Triggers: published GitHub Release
- Jobs: Pack → Upload package → Append checksum to release notes
- Runner: `ubuntu-latest`
- .NET version: `10.0.x`

`.github/workflows/nuget-release.yml`:
- Triggers: published GitHub Release
- Jobs: Pack → NuGet login (OIDC) → Publish to NuGet.org
- Runner: `ubuntu-latest`
- .NET version: `10.0.x`