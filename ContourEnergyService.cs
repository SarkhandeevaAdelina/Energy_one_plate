using System.Globalization;
using System.Text;
using static Diffraction.Core.DiffractionMath;

namespace Diffraction.WpfPrototype.Services;

public static class ContourEnergyService
{
    public static ContourEnergyResult Calculate(
        DifrOnLenta solver,
        CancellationToken cancellationToken,
        int points = 240,
        double marginScale = 1.0)
    {
        if (points < 16)
        {
            throw new ArgumentOutOfRangeException(nameof(points));
        }
        if (!double.IsFinite(marginScale) || marginScale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(marginScale));
        }

        double margin = Math.Max(solver.lambda, (solver.b - solver.a) / 4.0) * marginScale;
        double left = solver.a - margin;
        double right = solver.b + margin;
        List<ContourSide> sides = new List<ContourSide>();
        sides.Add(Integrate(solver, "Верх", left, margin, right, margin, 0, 1, points, true, cancellationToken));
        sides.Add(Integrate(solver, "Низ", left, -margin, right, -margin, 0, -1, points, false, cancellationToken));
        sides.Add(Integrate(solver, "Слева сверху", left, 0, left, margin, -1, 0, points, true, cancellationToken));
        sides.Add(Integrate(solver, "Слева снизу", left, -margin, left, 0, -1, 0, points, false, cancellationToken));
        sides.Add(Integrate(solver, "Справа сверху", right, 0, right, margin, 1, 0, points, true, cancellationToken));
        sides.Add(Integrate(solver, "Справа снизу", right, -margin, right, 0, 1, 0, points, false, cancellationToken));

        return new ContourEnergyResult(sides, solver.CalculatePlateIncidentEnergy(), solver.CalculateAbsorbedEnergy());
    }

    private static ContourSide Integrate(
        DifrOnLenta solver,
        string name,
        double x1,
        double z1,
        double x2,
        double z2,
        double nx,
        double nz,
        int points,
        bool upper,
        CancellationToken cancellationToken)
    {
        double length = Math.Sqrt((x2 - x1) * (x2 - x1) + (z2 - z1) * (z2 - z1));
        double step = length / points;
        double h = solver.lambda / 2000.0;
        double incident = 0;
        double scattered = 0;
        double interference = 0;
        double total = 0;

        for (int i = 0; i < points; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            double part = (i + 0.5) / points;
            double x = x1 + part * (x2 - x1);
            double z = z1 + part * (z2 - z1);
            Compl u0 = solver.u0(x, z);
            Compl u = solver.u(x, z);
            Compl us = u - u0;
            Compl d0 = (solver.u0(x + nx * h, z + nz * h) - solver.u0(x - nx * h, z - nz * h)) / (2 * h);
            Compl d = (solver.u(x + nx * h, z + nz * h) - solver.u(x - nx * h, z - nz * h)) / (2 * h);
            Compl ds = d - d0;

            incident += Flux(u0, d0) * step;
            scattered += Flux(us, ds) * step;
            interference += (Flux(u0, ds) + Flux(us, d0)) * step;
            total += Flux(u, d) * step;
        }

        return new ContourSide(name, upper, incident, scattered, interference, total);
    }

    private static double Flux(Compl field, Compl derivative)
    {
        return -0.5 * (field.Re * derivative.Im - field.Im * derivative.Re);
    }

    public static string BuildCsv(ContourEnergyResult result, string parameters = "")
    {
        StringBuilder csv = new StringBuilder();
        if (parameters.Length > 0)
        {
            csv.AppendLine("\"" + parameters.Replace("\"", "\"\"") + "\"");
        }
        csv.AppendLine("side,incident,scattered,interference,total,decomposition_residual");
        foreach (ContourSide side in result.Sides)
        {
            csv.AppendLine(string.Join(",", side.Name, Number(side.Incident), Number(side.Scattered),
                Number(side.Interference), Number(side.Total), Number(side.DecompositionResidual)));
        }
        csv.AppendLine();
        csv.AppendLine("quantity,value");
        csv.AppendLine("I_plate," + Number(result.PlateIncident));
        csv.AppendLine("I_contour," + Number(result.ContourIncident));
        csv.AppendLine("A_J," + Number(result.Absorbed));
        csv.AppendLine("scattered_upper," + Number(result.ScatteredUpper));
        csv.AppendLine("scattered_lower," + Number(result.ScatteredLower));
        csv.AppendLine("signed_total_flux," + Number(result.TotalFlux));
        csv.AppendLine("total_flux_plus_A_J," + Number(result.Residual));
        csv.AppendLine("residual_pct_I_plate," + Number(result.ErrorPercent));
        csv.AppendLine("input_scattered," + Number(result.InputScattered));
        csv.AppendLine("output_total," + Number(result.OutputTotal));
        csv.AppendLine("input_interference," + Number(result.InputInterference));
        csv.AppendLine("three_term_sum_pct_I_contour," + Number(result.ThreeTermPercent));
        csv.AppendLine("four_term_sum_pct_I_contour," + Number(result.FourTermPercent));
        return csv.ToString();
    }

    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}

public sealed class ContourSide
{
    public ContourSide(string name, bool upper, double incident, double scattered, double interference, double total)
    {
        Name = name;
        Upper = upper;
        Incident = incident;
        Scattered = scattered;
        Interference = interference;
        Total = total;
    }

    public string Name { get; }
    public bool Upper { get; }
    public double Incident { get; }
    public double Scattered { get; }
    public double Interference { get; }
    public double Total { get; }
    public double DecompositionResidual => Total - Incident - Scattered - Interference;
}

public sealed class ContourEnergyResult
{
    public ContourEnergyResult(IReadOnlyList<ContourSide> sides, double plateIncident, double absorbed)
    {
        Sides = sides;
        PlateIncident = plateIncident;
        Absorbed = absorbed;
        foreach (ContourSide side in sides)
        {
            TotalFlux += side.Total;
            if (side.Upper)
            {
                ScatteredUpper += side.Scattered;
            }
            else
            {
                ScatteredLower += side.Scattered;
            }
            if (side.Incident < -1e-10 * plateIncident)
            {
                ContourIncident -= side.Incident;
                InputScattered += side.Scattered;
                InputInterference += side.Interference;
            }
            else
            {
                OutputTotal += side.Total;
            }
        }
    }

    public IReadOnlyList<ContourSide> Sides { get; }
    public double PlateIncident { get; }
    public double ContourIncident { get; }
    public double Absorbed { get; }
    public double TotalFlux { get; }
    public double ScatteredUpper { get; }
    public double ScatteredLower { get; }
    public double InputScattered { get; }
    public double InputInterference { get; }
    public double OutputTotal { get; }
    public double Residual => TotalFlux + Absorbed;
    public double ErrorPercent => Math.Abs(Residual) / PlateIncident * 100;
    public double ThreeTermPercent => (InputScattered + OutputTotal + Absorbed) / ContourIncident * 100;
    public double FourTermPercent => (InputScattered + OutputTotal + Absorbed + InputInterference) / ContourIncident * 100;
    public string Summary => string.Format(CultureInfo.GetCultureInfo("ru-RU"),
        "Рассеяние сверху: {0:G8}; снизу: {1:G8}.\nПолный поток контура: {2:G8}; поглощение A_J: {3:G8}.\nНевязка (поток + A_J) / I_plate: {4:0.000000}%.\nПадающая мощность на пластину: {5:G8}; на вход контура: {6:G8}.",
        ScatteredUpper, ScatteredLower, TotalFlux, Absorbed, ErrorPercent, PlateIncident, ContourIncident);
}
