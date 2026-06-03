using System.Diagnostics.Metrics;
using FluentAssertions;
using Shared.Observability.Match;

namespace Tests.Observability;

public class MatchMetricsContractTests
{
    private static string DashboardJsonPath =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "observability", "dashboards", "match-performance.json"));

    [Fact]
    public void MatchMetrics_DefinesExpectedPrometheusNames()
    {
        MatchMetrics.PhaseDurationSeconds.Should().Be("sae_match_phase_duration_seconds");
        MatchMetrics.PhaseDurationSecondsBucket.Should().Be("sae_match_phase_duration_seconds_bucket");
        MatchMetrics.RequestsTotal.Should().Be("sae_match_requests_total");
        MatchMetrics.PhaseDurationUnit.Should().Be("s");
    }

    [Fact]
    public void MatchPerformanceDashboard_ReferencesExpectedPrometheusMetrics()
    {
        File.Exists(DashboardJsonPath).Should().BeTrue($"dashboard not found at {DashboardJsonPath}");

        var json = File.ReadAllText(DashboardJsonPath);

        json.Should().Contain(MatchMetrics.RequestsTotal);
        json.Should().Contain(MatchMetrics.PhaseDurationSecondsBucket);
        json.Should().Contain(MatchMetrics.PhaseDurationSecondsSum);
        json.Should().Contain(MatchMetrics.PhaseDurationSecondsCount);
        json.Should().Contain(MatchPhases.LeafPhasesPromRegex);
        json.Should().Contain(MatchPhases.Find);
    }

    [Fact]
    public void MatchTelemetry_RegistersExpectedInstruments()
    {
        using var telemetry = new MatchTelemetry();
        var instruments = new List<(string Name, string? Unit)>();

        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == MatchTelemetry.MeterName)
                {
                    meterListener.EnableMeasurementEvents(instrument);
                    instruments.Add((instrument.Name, instrument.Unit));
                }
            },
        };
        listener.Start();

        telemetry.RecordRequest(HttpOutcomes.Success);
        using (telemetry.TrackPhase(MatchPhases.Find)) { }

        instruments.Should().Contain(i =>
            i.Name == MatchMetrics.PhaseDuration && i.Unit == MatchMetrics.PhaseDurationUnit);
        instruments.Should().Contain(i => i.Name == MatchMetrics.Requests && i.Unit == null);
    }
}
