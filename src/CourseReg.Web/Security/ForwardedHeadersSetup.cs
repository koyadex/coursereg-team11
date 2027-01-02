using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace CourseReg.Web.Security;

// Chỉ tin X-Forwarded-For/Proto từ reverse proxy được khai báo tường minh (ForwardedHeaders:KnownProxies / KnownNetworks) theo ADR-07.
public static class ForwardedHeadersSetup
{
    public const string SectionName = "ForwardedHeaders";

    // Trả về null khi không cấu hình proxy nào để app bỏ qua hoàn toàn các header có thể bị giả mạo.
    public static ForwardedHeadersOptions? Create(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(SectionName);
        string[] proxies = section.GetSection("KnownProxies").Get<string[]>() ?? [];
        string[] networks = section.GetSection("KnownNetworks").Get<string[]>() ?? [];
        if (proxies.Length == 0 && networks.Length == 0)
        {
            return null;
        }

        ForwardedHeadersOptions options = new()
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        foreach (string proxy in proxies)
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        foreach (string network in networks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

        return options;
    }
}
