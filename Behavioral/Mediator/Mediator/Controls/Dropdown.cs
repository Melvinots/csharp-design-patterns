namespace Mediator.Controls;

/// <summary>A Concrete Colleague: a list from which the user selects one option.</summary>
public sealed class Dropdown(IFormMediator mediator) : FormControl(mediator)
{
    public IReadOnlyList<string> Options { get; private set; } = [];
    public string? Selected { get; private set; }

    /// <summary>For the user.</summary>
    public void Select(string option)
    {
        if (!Options.Contains(option))
            throw new ArgumentException($"'{option}' is not in the list.", nameof(option));

        Selected = option;
        ReportChange();
    }

    /// <summary>
    /// For the mediator. Keeps the selection if it is still possible.
    /// It does not report a change, because the mediator already knows and could end up in an endless loop.
    /// </summary>
    public void SetOptions(IEnumerable<string> options)
    {
        Options = [.. options];

        if (Selected is not null && !Options.Contains(Selected))
            Selected = null;
    }
}
