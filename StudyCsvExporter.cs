using System.Globalization;
using System.Text;
using Diffraction.WpfPrototype.Models;

namespace Diffraction.WpfPrototype.Services;

public static class StudyCsvExporter
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

    public static string BuildSkinDepthStudyCsv(IReadOnlyList<EnergyStudyRow> rows, string parametersSummary)
    {
        var builder = new StringBuilder();
        builder.AppendLine(Cell("Исследование изменения толщины скин-слоя"));
        builder.AppendLine(Cell(parametersSummary));
        AppendTable(builder, "δ, мкм", rows);
        return builder.ToString();
    }

    public static string BuildAngleStudyCsv(IReadOnlyList<EnergyStudyRow> idealRows,
        IReadOnlyList<EnergyStudyRow> skinRows, double skinDepthMicrometers, string parametersSummary)
    {
        var builder = new StringBuilder();
        builder.AppendLine(Cell("Исследование изменения угла падения"));
        builder.AppendLine(Cell(parametersSummary));
        builder.AppendLine(Cell("Таблица 1. Идеальный проводник (без скин-слоя)"));
        AppendTable(builder, "θ, °", idealRows);
        builder.AppendLine();
        builder.AppendLine(Cell("Таблица 2. Со скин-слоем (δ = " + Number(skinDepthMicrometers) + " мкм)"));
        AppendTable(builder, "θ, °", skinRows);
        return builder.ToString();
    }

    public static string BuildSingleRunCsv(EnergyStudyRow row, string parametersSummary)
    {
        return BuildSkinDepthStudyCsv(new[] { row }, parametersSummary);
    }

    private static void AppendTable(StringBuilder builder, string argumentHeader, IReadOnlyList<EnergyStudyRow> rows)
    {
        builder.AppendLine(Cell("Eref и Etr здесь — рассеяние вверх и вниз, а не полное прохождение. Все доли в % от P_ext, независимо рассчитанной энергии, извлечённой из падающей волны. Сумма = Eref + Etr + Eabs; дисбаланс = |100 − сумма|. Равенство потоков проверяется по отдельным интегралам."));
        string[] headers = { argumentHeader, "Eref %", "Etr %", "Eabs %", "Сумма %", "Δ %" };
        builder.AppendLine(string.Join(";", headers.Select(Cell)));
        foreach (EnergyStudyRow row in rows)
        {
            double[] values = { row.ArgumentValue, row.TableReflected, row.TableTransmitted,
                row.TableAbsorbed, row.TableSum, row.TableError };
            builder.AppendLine(string.Join(";", values.Select(Number)));
        }
    }

    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            return "н/д";
        }
        return value.ToString("0.000000", Culture);
    }

    private static string Cell(string text)
    {
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
