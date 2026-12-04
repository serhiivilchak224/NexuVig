namespace NexuVig.Dashboard;

// O Dashboard corre no Render, onde o relógio do servidor está em UTC.
// As horas mostradas ao utilizador são convertidas para a hora de Portugal.
public static class HoraLocal
{
    private static readonly TimeZoneInfo Fuso = ObterFuso();

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon"); }
        catch { return TimeZoneInfo.Local; }
    }

    public static DateTimeOffset Converter(DateTimeOffset data) => TimeZoneInfo.ConvertTime(data, Fuso);

    public static string Formatar(DateTimeOffset data, string formato) => Converter(data).ToString(formato);
}
