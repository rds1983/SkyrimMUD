using NLog.Config;
using NLog.Targets;

namespace SkyrimMUD.Tests;

public class LoggingTests
{
    [Fact]
    public void CreateConfiguration_adds_console_target_with_rules()
    {
        var configuration = Logging.CreateConfiguration();

        var target = Assert.IsType<ConsoleTarget>(Assert.Single(configuration.AllTargets));
        Assert.Equal(Logging.ConsoleTargetName, target.Name);
        Assert.Equal(Logging.Layout, target.Layout.ToString());
        Assert.NotEmpty(configuration.LoggingRules);
    }
}
