namespace SkyrimMUD.Tests;

internal sealed class TestRandom : Random
{
	public Func<int, int, int> IntHandler { get; set; } = (minValue, _) => minValue;

	public Func<double> DoubleHandler { get; set; } = () => 1d;

	public override int Next(int minValue, int maxValue)
	{
		return IntHandler(minValue, maxValue);
	}

	public override double NextDouble()
	{
		return DoubleHandler();
	}
}
