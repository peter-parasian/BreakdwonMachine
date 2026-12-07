namespace BreakdwonMachine.Options;

public sealed class WebClientOptions
{
    public const string SectionName = "WebClient";

    public string[] AllowedOrigins { get; set; } = [];
}