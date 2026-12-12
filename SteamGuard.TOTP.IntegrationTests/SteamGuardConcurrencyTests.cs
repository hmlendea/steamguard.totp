using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardConcurrencyTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenASingleInstance_WhenGeneratingCodesInParallel_ThenEveryCodeIsCorrect()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            ConcurrentBag<string> codes = [];

            Parallel.For(0, 1_000, _ => codes.Add(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey)));

            Assert.That(codes, Has.Count.EqualTo(1_000));
            Assert.That(codes.All(code => string.Equals(code, "TFJC6", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void GivenDistinctInstances_WhenGeneratingCodesInParallel_ThenEveryCodeIsCorrect()
        {
            ConcurrentBag<string> codes = [];

            Parallel.For(
                0,
                1_000,
                _ => codes.Add(new SteamGuard(new FixedTimeStepProvider(613)).GenerateAuthenticationCode(ReferenceTotpKey)));

            Assert.That(codes.All(code => string.Equals(code, "TFJC6", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void GivenDistinctInstances_WhenGeneratingCodesConcurrentlyForDistinctTimeSteps_ThenEachCodeMatchesItsTimeStep()
        {
            ConcurrentDictionary<long, string> outputs = new();

            Parallel.For(
                0,
                5_000,
                timeStep => outputs[timeStep] = CreateSteamGuard(timeStep).GenerateAuthenticationCode(ReferenceTotpKey));

            bool everyCodeMatches = outputs.All(pair => string.Equals(
                pair.Value,
                CreateSteamGuard(pair.Key).GenerateAuthenticationCode(ReferenceTotpKey),
                StringComparison.Ordinal));

            Assert.That(everyCodeMatches, Is.True);
            Assert.That(outputs, Has.Count.EqualTo(5_000));
        }

        [Test]
        public void GivenASharedInstance_WhenGeneratingCodesConcurrentlyForDistinctKeys_ThenNoExceptionIsThrown()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            string[] keys =
            [
                "JBSWY3DPEHPK3PXP",
                "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3",
                "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ",
                "MZXW6YTBOJQXE2LTEQ",
                "KRSXG5DSN5XA2Z3PNVQW2YLQ"
            ];

            Task[] tasks = keys
                .Select(key => Task.Run(() =>
                {
                    for (int iteration = 0; iteration < 500; iteration += 1)
                    {
                        string code = steamGuard.GenerateAuthenticationCode(key);

                        Assert.That(code, Has.Length.EqualTo(5));
                    }
                }))
                .ToArray();

            Assert.That(() => Task.WaitAll(tasks), Throws.Nothing);
        }

        [Test]
        public void GivenASharedInstance_WhenGeneratingCodesAcrossManyThreads_ThenTheResultIsStable()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            ConcurrentBag<string> codes = [];
            ParallelOptions options = new() { MaxDegreeOfParallelism = Environment.ProcessorCount * 2 };

            Parallel.For(0, 2_000, options, _ => codes.Add(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey)));

            Assert.That(codes.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenASharedInstance_WhenCancellingDuringConcurrentGeneration_ThenTheGeneratedCodesRemainValid()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            using CancellationTokenSource cancellation = new();
            ConcurrentBag<string> codes = [];
            Task generator = Task.Run(
                () =>
                {
                    while (!cancellation.IsCancellationRequested)
                    {
                        codes.Add(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey));
                    }
                });

            cancellation.CancelAfter(TimeSpan.FromMilliseconds(50));
            Assert.That(() => generator.Wait(), Throws.Nothing);
            Assert.That(codes.All(code => string.Equals(code, "TFJC6", StringComparison.Ordinal)), Is.True);
        }

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
