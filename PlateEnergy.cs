using System.Globalization;

namespace Diffraction.WpfPrototype.Models;

public sealed class PlateEnergy
{
    public PlateEnergy(double incident, double reflected, double transmitted, double absorbed, double interference)
    {
        Incident = incident;
        Reflected = reflected;
        Transmitted = transmitted;
        Absorbed = absorbed;
        Interference = interference;
    }

    public double Incident { get; }
    public double Reflected { get; }
    public double Transmitted { get; }
    public double Absorbed { get; }
    public double Interference { get; }
    public double ReflectedPercent => Reflected / Incident * 100.0;
    public double TransmittedPercent => Transmitted / Incident * 100.0;
    public double AbsorbedPercent => Absorbed / Incident * 100.0;
    public double InterferencePercent => Interference / Incident * 100.0;
    public double SumPercent => (Reflected + Transmitted + Absorbed) / Incident * 100.0;
    public double DifferencePercent => Math.Abs(SumPercent - 100.0);
    public double TotalPercent => (Reflected + Transmitted + Absorbed + Interference) / Incident * 100.0;
    public double ErrorPercent => Math.Abs(TotalPercent - 100.0);
    public string ReflectedDisplay => Format(ReflectedPercent);
    public string TransmittedDisplay => Format(TransmittedPercent);
    public string AbsorbedDisplay => Format(AbsorbedPercent);
    public string SumDisplay => Format(SumPercent);
    public string DifferenceDisplay => Format(DifferencePercent);
    public string InterferenceDisplay => Format(InterferencePercent);
    public string TotalDisplay => Format(TotalPercent);
    public string ErrorDisplay => Format(ErrorPercent);

    public string Summary
    {
        get
        {
            return "По поверхности пластины, % от падающей на неё энергии:\n"
                + "Рассеянный поток на входной стороне R: " + ReflectedDisplay + "; полный поток на обратной стороне T: " + TransmittedDisplay
                + "; поглощение: " + AbsorbedDisplay + ".\n"
                + "Интерференционный поток на входе: " + InterferenceDisplay
                + "%; полный баланс R + T + A + X: " + TotalDisplay + "%; невязка: " + ErrorDisplay + "%.\n"
                + "Прохождение — полный поток через обратную сторону в направлении падающей волны. "
                + "Отрицательный знак означает обратное направление потока. Интерференция рассчитана по полям.";
        }
    }

    private static string Format(double value)
    {
        if (!double.IsFinite(value))
        {
            return "н/д";
        }

        return value.ToString("0.000000", CultureInfo.GetCultureInfo("ru-RU"));
    }
}
