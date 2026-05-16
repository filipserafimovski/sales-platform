using System.Text.Json;
using SalesPlatform.Infrastructure.Serialization;

namespace SalesPlatform.Infrastructure.Tests.Serialization;

[TestFixture]
public sealed class UtcDateTimeJsonConverterTests
{
    private JsonSerializerOptions _options = null!;

    [SetUp]
    public void SetUp()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new UtcDateTimeJsonConverter());
    }

    [Test]
    public void Serialize_WritesUnspecifiedDateTimeAsUtc()
    {
        var value = new DateTime(2026, 5, 15, 13, 0, 0);

        var json = JsonSerializer.Serialize(value, _options);

        Assert.That(json, Is.EqualTo("\"2026-05-15T13:00:00.0000000Z\""));
    }

    [Test]
    public void Deserialize_ConvertsOffsetDateTimeToUtc()
    {
        const string json = "\"2026-05-15T15:00:00+02:00\"";

        var value = JsonSerializer.Deserialize<DateTime>(json, _options);

        Assert.Multiple(() =>
        {
            Assert.That(value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(value, Is.EqualTo(new DateTime(2026, 5, 15, 13, 0, 0, DateTimeKind.Utc)));
        });
    }
}
