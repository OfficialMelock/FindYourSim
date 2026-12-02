using System.Reflection;

namespace FindYourSim;

/// <summary>
/// Hard-baked application identity, copyright, and publisher constants.
/// Permanently embedded in both compile-time metadata and PE Win32 VersionInfo.
/// </summary>
public static class AppIdentity
{
    public const string AppName = "FindYourSim";
    public const string Tagline = "Deep-Search SIM-, Mobilfunk- & Reise-eSIM-Intelligenz";
    public const string Publisher = "OfficialMelock";
    public const string Copyright = "© 2026 OfficialMelock";
    public const string CopyrightFull = "© 2026 OfficialMelock. All Rights Reserved.";
    public const string Version = "3.0.0";
    public const string BuildDate = "2026-12-01";

    public static object ToClientPayload()
    {
        var asm = Assembly.GetExecutingAssembly();
        var company = asm.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? Publisher;
        var legal = asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? CopyrightFull;
        var product = asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? AppName;

        return new
        {
            appName = product,
            tagline = Tagline,
            publisher = company,
            copyright = Copyright,
            copyrightFull = legal,
            version = Version,
            buildDate = BuildDate
        };
    }
}
