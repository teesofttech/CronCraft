using System.Text.Json;
using CronCraft.Extensions;
using CronCraft.Models;

namespace CronCraft.Test;

[TestClass]
public sealed class UnixCronFixtureTest
{
    public static IEnumerable<object[]> Cases()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "unix-cron.json");
        using var data = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var item in data.RootElement.EnumerateArray())
        {
            yield return new object[]
            {
                item.GetProperty("expression").GetString()!,
                item.TryGetProperty("description", out var description) ? description.GetString()! : "",
                item.TryGetProperty("errorCode", out var error) ? error.GetString()! : ""
            };
        }
    }

    [TestMethod]
    [DynamicData(nameof(Cases), DynamicDataSourceType.Method)]
    public void UnixCron_SharedFixture_MatchesOutcome(string expression, string description, string errorCode)
    {
        bool success = expression.TryToHumanReadable(new CronSettings(), out var actual, out var error);
        if (errorCode.Length != 0)
        {
            Assert.IsFalse(success);
            Assert.AreEqual(errorCode, error?.Code);
        }
        else
        {
            Assert.IsTrue(success, error?.Message);
            if (description.Length != 0)
                Assert.AreEqual(description, actual);
        }
    }
}
