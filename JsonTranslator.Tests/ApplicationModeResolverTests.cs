using JsonTranslator.Models;
using JsonTranslator.Services;

namespace JsonTranslator.Tests;

public sealed class ApplicationModeResolverTests
{
    [Fact]
    public void Resolve_ReturnsConfigure_WhenConfigureArgumentIsPresent()
    {
        ApplicationMode result = ApplicationModeResolver.Resolve(["--configure"], isUserInteractive: true, isInputRedirected: false, isOutputRedirected: false);

        Assert.Equal(ApplicationMode.Configure, result);
    }

    [Fact]
    public void Resolve_ReturnsText_WhenInteractiveTerminalHasNoExplicitMode()
    {
        ApplicationMode result = ApplicationModeResolver.Resolve([], isUserInteractive: true, isInputRedirected: false, isOutputRedirected: false);

        Assert.Equal(ApplicationMode.Text, result);
    }

    [Fact]
    public void Resolve_ReturnsWorker_WhenOutputIsRedirected()
    {
        ApplicationMode result = ApplicationModeResolver.Resolve([], isUserInteractive: true, isInputRedirected: false, isOutputRedirected: true);

        Assert.Equal(ApplicationMode.Worker, result);
    }
}
