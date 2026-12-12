using System;
using System.Linq;
using System.Reflection;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class PublicContractTests
    {
        [Test]
        public void GivenProductionAssembly_WhenInspectingPublicSurface_ThenItMatchesTheDocumentedContracts()
        {
            string[] exportedTypes = ProductionArchitecture.Assembly.GetExportedTypes()
                .Select(type => type.FullName ?? string.Empty)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            string[] documentedTypes =
            [
                "SteamGuard.TOTP.ISteamGuard",
                "SteamGuard.TOTP.ITimeStepProvider",
                "SteamGuard.TOTP.SteamGuard",
                "SteamGuard.TOTP.TimeStepProvider"
            ];

            Assert.That(
                exportedTypes,
                Is.EqualTo(documentedTypes.OrderBy(name => name, StringComparer.Ordinal).ToArray()),
                "The public API surface must match the documented contracts.");
        }

        [TestCase(typeof(global::SteamGuard.TOTP.SteamGuard), typeof(global::SteamGuard.TOTP.ISteamGuard))]
        [TestCase(typeof(global::SteamGuard.TOTP.TimeStepProvider), typeof(global::SteamGuard.TOTP.ITimeStepProvider))]
        public void GivenImplementations_WhenInspectingContracts_ThenTheDocumentedInterfaceIsImplemented(Type implementation, Type contract)
        {
            Assert.That(implementation.IsClass, Is.True, $"{implementation.Name} must be a class.");
            Assert.That(implementation.IsAbstract, Is.False, $"{implementation.Name} must be a concrete class.");
            Assert.That(implementation.IsSealed, Is.True, $"{implementation.Name} must be sealed.");
            Assert.That(contract.IsAssignableFrom(implementation), Is.True, $"{implementation.Name} must implement {contract.Name}.");
        }

        [Test]
        public void GivenContracts_WhenInspectingDeclarations_ThenTheyExposeTheDocumentedSignatures()
        {
            Assert.That(typeof(global::SteamGuard.TOTP.ISteamGuard).IsInterface, Is.True, "ISteamGuard must be an interface.");
            Assert.That(typeof(global::SteamGuard.TOTP.ITimeStepProvider).IsInterface, Is.True, "ITimeStepProvider must be an interface.");

            MethodInfo? generateMethod = typeof(global::SteamGuard.TOTP.ISteamGuard).GetMethod("GenerateAuthenticationCode");
            Assert.That(generateMethod, Is.Not.Null, "ISteamGuard must declare GenerateAuthenticationCode.");
            Assert.That(generateMethod?.ReturnType, Is.EqualTo(typeof(string)), "GenerateAuthenticationCode must return string.");
            Assert.That(generateMethod?.GetParameters().Length, Is.EqualTo(1), "GenerateAuthenticationCode must accept one parameter.");
            Assert.That(generateMethod?.GetParameters()[0].ParameterType, Is.EqualTo(typeof(string)), "GenerateAuthenticationCode must accept a Base32 secret string.");

            MethodInfo? timeStepMethod = typeof(global::SteamGuard.TOTP.ITimeStepProvider).GetMethod("GetCurrentTimeStep");
            Assert.That(timeStepMethod, Is.Not.Null, "ITimeStepProvider must declare GetCurrentTimeStep.");
            Assert.That(timeStepMethod?.ReturnType, Is.EqualTo(typeof(long)), "GetCurrentTimeStep must return long.");
            Assert.That(timeStepMethod?.GetParameters(), Is.Empty, "GetCurrentTimeStep must not accept parameters.");
        }
    }
}