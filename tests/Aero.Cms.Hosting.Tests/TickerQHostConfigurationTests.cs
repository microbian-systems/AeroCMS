using Aero.AppServer;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using TickerQ.DependencyInjection;

namespace Aero.Cms.Hosting.Tests;

public sealed class TickerQHostConfigurationTests
{
    [Test]
    public void Configuration_is_deferred_and_scoped_to_each_host()
    {
        var first = Host.CreateApplicationBuilder();
        var second = Host.CreateApplicationBuilder();
        var calls = 0;
        first.ConfigureAeroTickerQ(_ => calls++).Should().BeSameAs(first);
        second.ConfigureAeroTickerQ(_ => calls++).Should().BeSameAs(second);
        calls.Should().Be(0);

        Action duplicate = () => first.ConfigureAeroTickerQ(_ => calls++);
        duplicate.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Configuration_after_the_scheduler_is_bound_is_rejected()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddTickerQ(options => options.UseApplicationNamespace("cms-fixture"));
        Action late = () => builder.ConfigureAeroTickerQ(_ => { });
        late.Should().Throw<InvalidOperationException>();
    }
}
