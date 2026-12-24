namespace Mediator.Controls;

/// <summary>A Concrete Colleague.</summary>
public sealed class Checkbox(IFormMediator mediator) : FormControl(mediator)
{
    public bool IsChecked { get; private set; }

    /// <summary>For the user.</summary>
    public void Toggle()
    {
        IsChecked = !IsChecked;
        ReportChange();
    }
}
