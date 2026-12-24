namespace Mediator.Controls;

/// <summary>The Mediator: the only thing a control knows about the world around it.</summary>
public interface IFormMediator
{
    /// <summary>Called by a control when the user did something with it.</summary>
    void OnChanged(FormControl control);
}
