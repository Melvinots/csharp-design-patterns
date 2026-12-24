namespace AbstractFactory.Interfaces;

/// <summary>An Abstract Product: writes an amount the way customers in a market expect it.</summary>
public interface IPriceFormatter
{
    string Format(decimal amount);
}
