using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace DiscordHook.Utils.Discord;

internal static class BotApiClient
{
    private static readonly Uri ApiBaseUri = new("https://cc-haven.net/api/discord-hook");
    private const int TimeoutMilliseconds = 15000;
    private const int MaxResponseBytes = 65536;
    private const uint SecureRequest = 0x00800000;
    private const uint DisableFeatureOption = 63;
    private const uint DisableRedirects = 0x00000002;
    private const uint StatusCodeQuery = 19 | 0x20000000;

    internal sealed class Response
    {
        internal int StatusCode { get; }
        internal string Body { get; }
        internal bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

        internal Response(int statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }
    }

    internal static Task<Response> PostAsync(string path, string json, string? token = null) =>
        Task.Run(() => Post(new Uri(ApiBaseUri.AbsoluteUri + path), json, token));

    private static unsafe Response Post(Uri url, string json, string? token)
    {
        if (url.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("The bot API URL must use HTTPS.");
        if (token != null && (token.IndexOf('\r') >= 0 || token.IndexOf('\n') >= 0))
            throw new ArgumentException("The bot token contains invalid header characters.");

        using var session = WinHttpOpen("DiscordHook", 0, null, null, 0);
        CheckHandle(session, "opening a WinHTTP session");
        Check(WinHttpSetTimeouts(session, TimeoutMilliseconds, TimeoutMilliseconds, TimeoutMilliseconds, TimeoutMilliseconds),
            "setting WinHTTP timeouts");

        using var connection = WinHttpConnect(session, url.Host, (ushort)url.Port, 0);
        CheckHandle(connection, "connecting to the bot API");
        using var request = WinHttpOpenRequest(connection, "POST", url.PathAndQuery, null, null, IntPtr.Zero, SecureRequest);
        CheckHandle(request, "opening the bot API request");
        uint disabled = DisableRedirects;
        Check(WinHttpSetOption(request, DisableFeatureOption, ref disabled, sizeof(uint)), "disabling redirects");

        string headers = "Content-Type: application/json\r\n";
        if (token != null) headers += $"Authorization: Bearer {token}\r\n";
        byte[] body = Encoding.UTF8.GetBytes(json);
        fixed (byte* bodyPointer = body)
        {
            Check(WinHttpSendRequest(request, headers, (uint)headers.Length, (IntPtr)bodyPointer,
                (uint)body.Length, (uint)body.Length, UIntPtr.Zero), "sending the bot API request");
            Check(WinHttpReceiveResponse(request, IntPtr.Zero), "receiving the bot API response");
        }

        uint statusLength = sizeof(uint);
        Check(WinHttpQueryHeaders(request, StatusCodeQuery, null, out uint status, ref statusLength, IntPtr.Zero),
            "reading the bot API status");

        using var response = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            Check(WinHttpReadData(request, buffer, (uint)buffer.Length, out uint read), "reading the bot API response");
            if (read == 0) break;
            if (response.Length + read > MaxResponseBytes)
                throw new InvalidDataException("The bot API response exceeded the size limit.");
            response.Write(buffer, 0, (int)read);
        }
        return new Response((int)status, Encoding.UTF8.GetString(response.ToArray()));
    }

    private static void Check(bool success, string operation)
    {
        if (!success)
        {
            int error = Marshal.GetLastWin32Error();
            throw new Win32Exception(error, $"WinHTTP failed while {operation} (error {error}).");
        }
    }

    private static void CheckHandle(WinHttpHandle handle, string operation)
    {
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            throw new Win32Exception(error, $"WinHTTP failed while {operation} (error {error}).");
        }
    }

    private sealed class WinHttpHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public WinHttpHandle() : base(true) { }
        protected override bool ReleaseHandle() => WinHttpCloseHandle(handle);
    }

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern WinHttpHandle WinHttpOpen(string agent, uint accessType, string? proxy, string? proxyBypass, uint flags);

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpSetTimeouts(WinHttpHandle handle, int resolve, int connect, int send, int receive);

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern WinHttpHandle WinHttpConnect(WinHttpHandle session, string server, ushort port, uint reserved);

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern WinHttpHandle WinHttpOpenRequest(WinHttpHandle connection, string verb, string path,
        string? version, string? referrer, IntPtr acceptTypes, uint flags);

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpSetOption(WinHttpHandle handle, uint option, ref uint value, uint length);

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpSendRequest(WinHttpHandle request, string headers, uint headerLength,
        IntPtr data, uint dataLength, uint totalLength, UIntPtr context);

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpReceiveResponse(WinHttpHandle request, IntPtr reserved);

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpQueryHeaders(WinHttpHandle request, uint level, string? name,
        out uint buffer, ref uint length, IntPtr index);

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpReadData(WinHttpHandle request, [Out] byte[] buffer, uint length, out uint read);

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpCloseHandle(IntPtr handle);
}
