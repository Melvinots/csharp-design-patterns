using Mediator.Controls;

namespace Mediator.Tests.Fakes;

/// <summary>Remembers which controls reported a change.</summary>
public sealed class FakeMediator : IFormMediator
{
    public List<FormControl> Reports { get; } = [];

    public void OnChanged(FormControl control) => Reports.Add(control);
}
