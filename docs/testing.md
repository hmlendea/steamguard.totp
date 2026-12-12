# Testing

## Overview

This document describes the testing strategy, test structure, and how to run tests for the SteamGuard.TOTP library.

## Test Project Structure

```
SteamGuard.TOTP.UnitTests/
├── SteamGuard.TOTP.UnitTests.csproj
├── SteamGuardTests.cs
└── Utils/
    └── FixedTimeStepProvider.cs

SteamGuard.TOTP.ArchitectureTests/
├── SteamGuard.TOTP.ArchitectureTests.csproj
├── ArchitectureResources.cs
├── EmbeddedSources.cs
├── ProductionArchitecture.cs
├── CodingConventionTests.cs
├── DependencyTests.cs
├── InterfaceConventionTests.cs
├── NamespaceAndUsingConventionTests.cs
├── ProductionIsolationTests.cs
├── ProjectConventionTests.cs
├── PublicContractTests.cs
├── SourceFileConventionTests.cs
└── TestSourceConventionTests.cs

SteamGuard.TOTP.IntegrationTests/
├── SteamGuard.TOTP.IntegrationTests.csproj
├── SteamGuardAlphabetCoverageTests.cs
├── SteamGuardBulkLoadTests.cs
├── SteamGuardConcurrencyTests.cs
├── SteamGuardConstructionTests.cs
├── SteamGuardCultureTests.cs
├── SteamGuardEncodingTests.cs
├── SteamGuardInputValidationTests.cs
├── SteamGuardKnownVectorTests.cs
├── SteamGuardRandomisedAgreementTests.cs
├── SteamGuardReferenceAgreementTests.cs
├── SteamGuardScenarioTests.cs
├── SteamGuardStatelessnessTests.cs
├── SteamGuardTimeStepIntegrationTests.cs
├── ReferenceSteamCodeTests.cs
└── TimeSteps/
    ├── FixedTimeStepProvider.cs
    ├── RecordingTimeStepProvider.cs
    ├── ReferenceSteamCode.cs
    ├── SequencedTimeStepProvider.cs
    ├── ThrowingTimeStepProvider.cs
    ├── TimeStepProviderTests.cs
    └── TimeStepSequenceTests.cs
```

## Test Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.NET.Test.Sdk | 18.3.0 | Test runner |
| NUnit | 4.5.1 | Test framework |
| NUnit3TestAdapter | 6.2.0 | VS Test integration |
| Moq | 4.20.72 | Mocking |
| TngTech.ArchUnitNET.NUnit | 0.13.5 | Compiled dependency rules |
| Microsoft.CodeAnalysis.CSharp | 5.12.0 | Roslyn source and syntax analysis |

## Running Tests

### All Tests

```bash
# From solution root
dotnet test SteamGuard.TOTP.slnx --configuration Release

# From test project
dotnet test SteamGuard.TOTP.UnitTests/SteamGuard.TOTP.UnitTests.csproj --configuration Release
```

### With Verbose Output

```bash
dotnet test --logger "console;verbosity=detailed"
```

### With TRX Output

```bash
dotnet test --logger "trx;LogFileName=test_results.trx"
```

### Specific Tests

```bash
# By class
dotnet test --filter "FullyQualifiedName~SteamGuardTests"

# By method
dotnet test --filter "FullyQualifiedName~GenerateAuthenticationCode_KnownVector"

# By trait
dotnet test --filter "Category=Unit"
```

### With Coverage

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./coverage.xml
```

## Test Categories

### 1. Known vector tests

```csharp
[Test]
public void GenerateAuthenticationCode_KnownVector_ReturnsExpectedCode()
{
    var provider = new FixedTimeStepProvider(613);
    var steamGuard = new SteamGuard(provider);

    string code = steamGuard.GenerateAuthenticationCode("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3");

    Assert.That(code, Is.EqualTo("D57RM"));
}
```

### 2. Code Format Tests

```csharp
[Test]
public void GenerateAuthenticationCode_ReturnsFiveCharacters()
{
    var steamGuard = new SteamGuard();
    string code = steamGuard.GenerateAuthenticationCode("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ");

    Assert.That(code.Length, Is.EqualTo(5));
}

[Test]
public void GenerateAuthenticationCode_UsesSteamAlphabet()
{
    var steamGuard = new SteamGuard();
    string code = steamGuard.GenerateAuthenticationCode("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ");

    Assert.That(code.All(c => "23456789BCDFGHJKMNPQRTVWXY".Contains(c)), Is.True);
}
```

### 3. Error Handling Tests

```csharp
[Test]
public void GenerateAuthenticationCode_NullSecret_ThrowsArgumentNullException()
{
    var steamGuard = new SteamGuard();

    Assert.Throws<ArgumentNullException>(() => steamGuard.GenerateAuthenticationCode(null));
}

[Test]
public void GenerateAuthenticationCode_EmptySecret_ThrowsArgumentException()
{
    var steamGuard = new SteamGuard();

    Assert.Throws<ArgumentException>(() => steamGuard.GenerateAuthenticationCode(""));
}

[Test]
public void GenerateAuthenticationCode_InvalidBase32_ThrowsFormatException()
{
    var steamGuard = new SteamGuard();

    Assert.Throws<FormatException>(() => steamGuard.GenerateAuthenticationCode("INVALID!@#"));
}
```

### 4. Time Step Tests

```csharp
[Test]
public void TimeStepProvider_ReturnsNonNegative()
{
    var provider = new TimeStepProvider();

    Assert.That(provider.GetCurrentTimeStep(), Is.GreaterThanOrEqualTo(0));
}

[Test]
public void FixedTimeStepProvider_ReturnsFixedValue()
{
    var provider = new FixedTimeStepProvider(123456789L);

    Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(123456789L));
}
```

### 5. Mocking Tests

```csharp
[Test]
public void GenerateAuthenticationCode_UsesInjectedTimeStep()
{
    var mockProvider = new Mock<ITimeStepProvider>();
    mockProvider.Setup(p => p.GetCurrentTimeStep()).Returns(123456789L);

    var steamGuard = new SteamGuard(mockProvider.Object);
    string code = steamGuard.GenerateAuthenticationCode("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ");

    mockProvider.Verify(p => p.GetCurrentTimeStep(), Times.Once);
}
```

## Architecture and Fitness Tests

The `SteamGuard.TOTP.ArchitectureTests` project enforces the documented architecture and project conventions. It loads the production assembly explicitly through ArchUnitNET and analyses the embedded production and unit-test sources with Roslyn.

| Fixture | Enforces |
|---------|----------|
| `DependencyTests` | Dependency direction, abstraction boundaries, acyclic direction, forbidden framework references |
| `PublicContractTests` | Public API surface and documented signatures |
| `ProductionIsolationTests` | Absence of test dependencies and `InternalsVisibleTo` |
| `ProjectConventionTests` | Target framework, nullable, language version, package ordering, solution shape |
| `SourceFileConventionTests` | One declared type per file and case-sensitive filename matching |
| `NamespaceAndUsingConventionTests` | Block namespaces, folder correspondence, using placement and ordering |
| `InterfaceConventionTests` | Interface naming, accessibility, and colocated contracts |
| `CodingConventionTests` | Forbidden syntax, explicit accessibility, braces, and parameter limits |
| `TestSourceConventionTests` | Fixture naming, assertions, and restricted non-public reflection |

Run the architecture tests together with the unit tests, or target the project directly:

```bash
dotnet test SteamGuard.TOTP.ArchitectureTests/SteamGuard.TOTP.ArchitectureTests.csproj --configuration Release
```

## Test Coverage

### Current Coverage

| Component | Coverage |
|-----------|----------|
| `SteamGuard.GenerateAuthenticationCode` | Covered by unit and integration tests |
| `SteamGuard` constructors | Covered |
| `TimeStepProvider.GetCurrentTimeStep` | Covered |
| `FixedTimeStepProvider.GetCurrentTimeStep` | Covered |
| Error paths | Covered for null, blank, and invalid Base32 input |

### Coverage Gaps

| Area | Status | Reason |
|------|--------|--------|
| Internal methods | Indirectly covered | Exercised through public methods |
| Clock skew scenarios | Covered at boundary steps | `SteamGuardTimeStepIntegrationTests` tests adjacent time steps |
| Concurrent access | Covered | `SteamGuardConcurrencyTests` exercises concurrent generation |

## CI/CD Integration

### GitHub Actions

```yaml
# .github/workflows/dotnet.yml
- name: Test
  run: dotnet test SteamGuard.TOTP.slnx --configuration Release --no-build --logger "trx"
```

### Quality Gates

```yaml
# Required for PR merge
- All tests pass
- No test regressions
- Coverage maintained
```

## Test Maintenance

### Adding New Tests

1. Add test method to `SteamGuardTests.cs`
2. Follow naming convention: `MethodName_Scenario_ExpectedResult`
3. Use `FixedTimeStepProvider` for deterministic tests
4. Add known vectors for new algorithms

### Updating Tests

- Update when algorithm changes
- Add regression tests for bugs
- Keep test vectors synchronized with Steam

## Debugging Tests

### Visual Studio

1. Open Test Explorer
2. Right-click test → Debug
3. Set breakpoints in test or source

### VS Code

```json
// launch.json
{
  "type": "coreclr",
  "request": "launch",
  "name": "Debug Test",
  "program": "dotnet",
  "args": ["test", "--filter", "FullyQualifiedName~TestMethodName"],
  "cwd": "${workspaceFolder}/SteamGuard.TOTP.UnitTests"
}
```

### Command Line

```bash
# Run single test with output
dotnet test --filter "FullyQualifiedName~TestMethodName" --logger "console;verbosity=detailed"
```

## Related Documents

- [Test Execution Flow](../flows/test-execution.md)
- [Core Implementation](../components/core-implementation.md)
- [Error Handling](error-handling.md)
- [Build and Deployment](build-and-deployment.md)