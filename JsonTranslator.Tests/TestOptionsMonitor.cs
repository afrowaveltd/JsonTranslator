using Microsoft.Extensions.Options;

namespace JsonTranslator.Tests;

internal sealed class TestOptionsMonitor<TOptions> : IOptionsMonitor<TOptions>
    where TOptions : class
{
    private TOptions _currentValue;

    public TestOptionsMonitor(TOptions currentValue)
    {
        _currentValue = currentValue;
    }

    public TOptions CurrentValue => _currentValue;

    public TOptions Get(string? name)
        => _currentValue;

    public IDisposable? OnChange(Action<TOptions, string?> listener)
        => null;

    public void Update(TOptions newValue)
    {
        _currentValue = newValue;
    }
}
