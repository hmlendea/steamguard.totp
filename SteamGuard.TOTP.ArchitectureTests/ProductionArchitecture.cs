using System.Reflection;

using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

using Assembly = System.Reflection.Assembly;

namespace SteamGuard.TOTP.ArchitectureTests
{
    internal static class ProductionArchitecture
    {
        internal static readonly Assembly Assembly = typeof(global::SteamGuard.TOTP.SteamGuard).Assembly;

        internal static readonly Architecture Model = new ArchLoader()
            .LoadAssemblies(Assembly)
            .Build();
    }
}
