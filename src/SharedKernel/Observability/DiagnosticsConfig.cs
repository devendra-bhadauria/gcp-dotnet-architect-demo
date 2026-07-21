using System.Diagnostics;

namespace SharedKernel.Observability;

public static class DiagnosticsConfig
{
    public const string ServiceName = "gcp-architect-demo";
    public static readonly ActivitySource ActivitySource = new(ServiceName);
}
