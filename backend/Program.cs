using System.Globalization;
using System.Runtime.InteropServices;

try
{
    using var session = new SessionManager();
    uint cookie = session.InhibitSuspend();
    try
    {
        Console.WriteLine("READY");
        Console.Out.Flush();
        using Stream parentPipe = Console.OpenStandardInput();
        // The extension closes this pipe when the user turns Stay Awake off.
        while (parentPipe.ReadByte() != -1) { }
    }
    finally
    {
        session.Release(cookie);
    }

    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Stay Awake: {error.Message}");
    return 1;
}

sealed class SessionManager : IDisposable
{
    private const string Gio = "libgio-2.0.so.0";
    private const string GLib = "libglib-2.0.so.0";
    private const string GObject = "libgobject-2.0.so.0";
    private const string Service = "org.gnome.SessionManager";
    private const string ObjectPath = "/org/gnome/SessionManager";
    private const int SessionBus = 2;
    private const int TimeoutMs = 5000;

    private readonly nint connection;

    public SessionManager()
    {
        connection = Require(g_bus_get_sync(SessionBus, 0, out nint error), error);
    }

    public uint InhibitSuspend()
    {
        // Flag 4 inhibits suspend while leaving GNOME's idle and screen-lock policy in effect.
        nint response = Call("Inhibit", "('Stay Awake', uint32 0, 'Keep the system awake', uint32 4)");
        try
        {
            nint cookie = g_variant_get_child_value(response, 0);
            try
            {
                return g_variant_get_uint32(cookie);
            }
            finally
            {
                g_variant_unref(cookie);
            }
        }
        finally
        {
            g_variant_unref(response);
        }
    }

    public void Release(uint cookie)
    {
        string argument = cookie.ToString(CultureInfo.InvariantCulture);
        g_variant_unref(Call("Uninhibit", $"(uint32 {argument},)"));
    }

    public void Dispose() => g_object_unref(connection);

    private nint Call(string method, string arguments)
    {
        nint parameters = Require(g_variant_parse(0, arguments, 0, 0, out nint parseError), parseError);
        // GIO takes ownership of the floating parameter reference returned by g_variant_parse.
        nint reply = g_dbus_connection_call_sync(
            connection, Service, ObjectPath, Service, method, parameters, 0, 0, TimeoutMs, 0,
            out nint callError);
        return Require(reply, callError);
    }

    private static nint Require(nint value, nint error)
    {
        if (value != 0)
            return value;

        if (error == 0)
            throw new InvalidOperationException("GNOME D-Bus returned no result.");

        try
        {
            var details = Marshal.PtrToStructure<GError>(error);
            throw new InvalidOperationException(Marshal.PtrToStringUTF8(details.Message));
        }
        finally
        {
            g_error_free(error);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GError
    {
        public uint Domain;
        public int Code;
        public nint Message;
    }

    [DllImport(Gio)]
    private static extern nint g_bus_get_sync(int busType, nint cancellable, out nint error);

    [DllImport(Gio)]
    private static extern nint g_dbus_connection_call_sync(
        nint connection, string busName, string objectPath, string interfaceName, string method,
        nint parameters, nint replyType, int flags, int timeout, nint cancellable, out nint error);

    [DllImport(GLib)]
    private static extern nint g_variant_parse(
        nint type, string text, nint limit, nint endPointer, out nint error);

    [DllImport(GLib)]
    private static extern nint g_variant_get_child_value(nint value, nuint index);

    [DllImport(GLib)]
    private static extern uint g_variant_get_uint32(nint value);

    [DllImport(GLib)]
    private static extern void g_variant_unref(nint value);

    [DllImport(GLib)]
    private static extern void g_error_free(nint error);

    [DllImport(GObject)]
    private static extern void g_object_unref(nint obj);
}
