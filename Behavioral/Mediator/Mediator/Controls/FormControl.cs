namespace Mediator.Controls;

/// <summary>The Colleague: a part of a form. It reports to the mediator and never talks to another control.</summary>
public abstract class FormControl
{
    private readonly IFormMediator _mediator;

    protected FormControl(IFormMediator mediator)
        => _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

    protected void ReportChange() => _mediator.OnChanged(this);
}
