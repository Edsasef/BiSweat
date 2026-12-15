using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BiSweat.Services;

public static class NetworkHelper
{
    public static string GetLanBaseUrl(HttpRequest request)
    {
        var scheme = request.Scheme;
        var hostName = request.Host.Host;

        // Cloud / public domain (Railway, Fly.io, custom domain): use exact public origin
        var isLocalHost = string.Equals(hostName, "localhost", StringComparison.OrdinalIgnoreCase)
                          || hostName == "127.0.0.1"
                          || hostName == "0.0.0.0"
                          || hostName == "::1";

        if (!isLocalHost && !string.IsNullOrWhiteSpace(hostName))
            return $"{scheme}://{request.Host}";

        var port = request.Host.Port ?? 5088;
        var lanIp = GetLocalIpv4Address();
        if (!string.IsNullOrWhiteSpace(lanIp))
            return $"{scheme}://{lanIp}:{port}";

        return $"{scheme}://{request.Host}";
    }

    public static string? GetLocalIpv4Address()
    {
        try
        {
            var candidates = new List<(int Priority, string Ip)>();

            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

                var desc = $"{ni.Name} {ni.Description}".ToLowerInvariant();
                if (desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("vbox") || desc.Contains("hyper-v") || desc.Contains("wsl"))
                    continue;

                var props = ni.GetIPProperties();
                var hasGateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(g.Address));

                foreach (var ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    var ip = ua.Address.ToString();
                    if (ip.StartsWith("169.254.")) continue;

                    int priority = 0;
                    if (hasGateway) priority += 10;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) priority += 5;
                    if (ip.StartsWith("192.168.")) priority += 3;
                    else if (ip.StartsWith("10.")) priority += 2;

                    candidates.Add((priority, ip));
                }
            }

            return candidates.OrderByDescending(c => c.Priority).FirstOrDefault().Ip;
        }
        catch
        {
            return null;
        }
    }
}
