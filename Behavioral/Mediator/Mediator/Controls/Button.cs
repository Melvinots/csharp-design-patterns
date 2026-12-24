namespace Mediator.Controls;

/// <summary>A Concrete Colleague. It does not know why it is enabled or what a click does.</summary>
public sealed class Button(IFormMediator mediator) : FormControl(mediator)
{
    /// <summary>Set by the mediator.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>For the user.</summary>
    public void Click()
    {
        if (!IsEnabled)
            throw new InvalidOperationException("The button is disabled.");

        ReportChange();
    }
}
