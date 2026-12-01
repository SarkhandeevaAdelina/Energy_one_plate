using System.Globalization;
using System.Text;
using static Diffraction.Core.DiffractionMath;

namespace Diffraction.WpfPrototype.Services;

public static class SheetFieldsService
{
    public static SheetFieldsResult Calculate(DifrOnLenta solver, CancellationToken cancellationToken)
    {
        List<SheetPoint> points = new List<SheetPoint>();
        double k = 2 * Math.PI / solver.lambda;
        Compl factor = new Compl(0, -1.0 / k);
        for (int i = 0; i < 201; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            double x = solver.a + (solver.b - solver.a) * (i + 0.5) / 201;
            Compl field = solver.u_on_strip(x);
            Compl above = solver.NormalDerivativeAbove(x);
            Compl below = solver.NormalDerivativeBelow(x);
            points.Add(new SheetPoint
            {
                X = x,
                HAbove = factor * above,
                HBelow = factor * below,
                Current = factor * solver.CurrentDensity(x),
                FluxAbove = Flux(field, above),
                FluxBelow = Flux(field, below)
            });
        }

        return new SheetFieldsResult(points, solver.CalculatePlateFluxComponents(), solver.CalculateAbsorbedEnergy());
    }

    private static double Flux(Compl field, Compl derivative)
    {
        return -0.5 * (field.Re * derivative.Im - field.Im * derivative.Re);
    }

    public static string BuildCsv(SheetFieldsResult result, string parameters)
    {
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("\"" + parameters.Replace("\"", "\"\"") + "\"");
        csv.AppendLine("h = Z0*Hx/E0; j = Z0*Ky/E0; flux uses core scalar units; both Pz signs refer to +z");
        csv.AppendLine("x_um,h_above_re,h_above_im,h_below_re,h_below_im,j_re,j_im,Pz_above,Pz_below");
        foreach (SheetPoint point in result.Points)
        {
            double[] values = { point.X, point.HAbove.Re, point.HAbove.Im,
                point.HBelow.Re, point.HBelow.Im, point.Current.Re, point.Current.Im,
                point.FluxAbove, point.FluxBelow };
            csv.AppendLine(string.Join(",", values.Select(Number)));
        }
        csv.AppendLine();
        csv.AppendLine("quantity,value");
        csv.AppendLine("I_plate," + Number(result.Flux.Incident));
        csv.AppendLine("R_plate," + Number(result.Flux.Reflected));
        csv.AppendLine("T_full_signed_plate," + Number(result.Flux.OppositeSideSignedFlux));
        csv.AppendLine("interference_plate," + Number(result.Flux.Interference));
        csv.AppendLine("integral_Pz_above," + Number(result.Flux.AboveFlux));
        csv.AppendLine("integral_Pz_below," + Number(result.Flux.BelowFlux));
        csv.AppendLine("A_flux," + Number(result.Flux.AbsorbedFromFlux));
        csv.AppendLine("A_J," + Number(result.Absorbed));
        return csv.ToString();
    }

    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}

public sealed class SheetPoint
{
    public double X { get; init; }
    public required Compl HAbove { get; init; }
    public required Compl HBelow { get; init; }
    public required Compl Current { get; init; }
    public double FluxAbove { get; init; }
    public double FluxBelow { get; init; }
}

public sealed class SheetFieldsResult
{
    public SheetFieldsResult(IReadOnlyList<SheetPoint> points, DifrOnLenta.PlateFluxComponents flux, double absorbed)
    {
        Points = points;
        Flux = flux;
        Absorbed = absorbed;
    }

    public IReadOnlyList<SheetPoint> Points { get; }
    public DifrOnLenta.PlateFluxComponents Flux { get; }
    public double Absorbed { get; }
    public string Summary
    {
        get
        {
            SheetPoint middle = Points[Points.Count / 2];
            return string.Format(CultureInfo.GetCultureInfo("ru-RU"),
                "Полные потоки Pz: сверху {0:G7}; снизу {1:G7}. Оба знака — вдоль +z.\n" +
                "Поглощение из разности потоков: {2:G7}; по току: {3:G7}.\n" +
                "В середине листа x = {4:G5}: |h сверху| = {5:G6}; |h снизу| = {6:G6}; |j| = {7:G6}.\n" +
                "h = Z₀Hx/E₀, j = Z₀Kᵧ/E₀. Сравнение магнитных полей не требует их равенства. Профиль и комплексные значения сохранены в CSV.",
                Flux.AboveFlux, Flux.BelowFlux, Flux.AbsorbedFromFlux, Absorbed,
                middle.X, Compl.Abs(middle.HAbove), Compl.Abs(middle.HBelow), Compl.Abs(middle.Current));
        }
    }
}
