using System.Diagnostics;
using SalesPlatform.Infrastructure.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace SalesPlatform.Infrastructure.Tests.Logging
{
    [TestFixture]
    public class ActivityTraceEnricherTests
    {
        [Test]
        public void Enrich_AddsTraceAndSpanIds_WhenActivityExists()
        {
            var sink = new CapturingSink();
            using var logger = CreateLogger(sink);

            using var activity = new Activity("test-operation");
            activity.Start();

            logger.Information("trace test");

            Assert.That(sink.Events, Has.Count.EqualTo(1));

            var logEvent = sink.Events.Single();

            Assert.Multiple(() =>
            {
                Assert.That(
                    logEvent.Properties["TraceId"].ToString().Trim('"'),
                    Is.EqualTo(activity.TraceId.ToString())
                );
                Assert.That(
                    logEvent.Properties["SpanId"].ToString().Trim('"'),
                    Is.EqualTo(activity.SpanId.ToString())
                );
            });
        }

        [Test]
        public void Enrich_DoesNotAddTraceProperties_WhenActivityDoesNotExist()
        {
            var sink = new CapturingSink();
            using var logger = CreateLogger(sink);

            logger.Information("trace test");

            Assert.That(sink.Events, Has.Count.EqualTo(1));

            var logEvent = sink.Events.Single();

            Assert.That(logEvent.Properties.ContainsKey("TraceId"), Is.False);
            Assert.That(logEvent.Properties.ContainsKey("SpanId"), Is.False);
        }

        private static Logger CreateLogger(ILogEventSink sink)
        {
            return new LoggerConfiguration()
                .Enrich.With<ActivityTraceEnricher>()
                .WriteTo.Sink(sink)
                .CreateLogger();
        }

        private sealed class CapturingSink : ILogEventSink
        {
            public List<LogEvent> Events { get; } = [];

            public void Emit(LogEvent logEvent)
            {
                Events.Add(logEvent);
            }
        }
    }
}
