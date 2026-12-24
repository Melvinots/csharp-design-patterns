using Mediator.Controls;
using Mediator.Tests.Fakes;

namespace Mediator.Tests.Controls;

/// <summary>The controls work without a checkout form, which proves that they do not depend on it.</summary>
public sealed class ControlTests
{
    private readonly FakeMediator _mediator = new();

    // ---------- Dropdown

    [Fact]
    public void Dropdown_Select_ReportsItself()
    {
        var dropdown = new Dropdown(_mediator);
        dropdown.SetOptions(["A", "B"]);

        dropdown.Select("B");

        Assert.Equal("B", dropdown.Selected);
        Assert.Same(dropdown, Assert.Single(_mediator.Reports));
    }

    [Fact]
    public void Dropdown_SelectUnknownOption_Throws_AndReportsNothing()
    {
        var dropdown = new Dropdown(_mediator);
        dropdown.SetOptions(["A"]);

        Assert.Throws<ArgumentException>("option", () => dropdown.Select("X"));

        Assert.Null(dropdown.Selected);
        Assert.Empty(_mediator.Reports);
    }

    [Theory]
    [InlineData("A", null)]
    [InlineData("B", "B")]
    public void Dropdown_NewOptions_KeepTheSelectionOnlyIfItStillExists(string selected, string? expected)
    {
        var dropdown = new Dropdown(_mediator);
        dropdown.SetOptions(["A", "B"]);
        dropdown.Select(selected);
        _mediator.Reports.Clear();

        dropdown.SetOptions(["B", "C"]);

        Assert.Equal(["B", "C"], dropdown.Options);
        Assert.Equal(expected, dropdown.Selected);
        Assert.Empty(_mediator.Reports); // otherwise the mediator could end up in an endless loop
    }

    // ---------- Checkbox and button

    [Fact]
    public void Checkbox_Toggle_SwitchesAndReportsEachTime()
    {
        var checkbox = new Checkbox(_mediator);

        checkbox.Toggle();
        Assert.True(checkbox.IsChecked);

        checkbox.Toggle();
        Assert.False(checkbox.IsChecked);

        Assert.Equal([checkbox, checkbox], _mediator.Reports);
    }

    [Fact]
    public void Button_ReportsAClick_OnlyWhenEnabled()
    {
        var button = new Button(_mediator);

        Assert.Throws<InvalidOperationException>(button.Click);
        Assert.Empty(_mediator.Reports);

        button.IsEnabled = true;
        button.Click();
        Assert.Same(button, Assert.Single(_mediator.Reports));
    }

    [Fact]
    public void Control_NeedsAMediator()
    {
        Assert.Throws<ArgumentNullException>(() => new Checkbox(null!));
    }
}
