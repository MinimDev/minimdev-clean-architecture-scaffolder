using System.Reflection;
using System.Runtime.InteropServices;

namespace ArchStudio.Services;

public class NativeCursorService
{
    private object? _platformView;
    private PropertyInfo? _protectedCursorProp;

#if WINDOWS
    private const int IDC_ARROW = 32512;
    private const int IDC_SIZEWE = 32644;

    [DllImport("user32.dll")]
    private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

    [DllImport("user32.dll")]
    private static extern IntPtr SetCursor(IntPtr hCursor);

    private static readonly IntPtr SizeWeCursor = LoadCursor(IntPtr.Zero, IDC_SIZEWE);
    private static readonly IntPtr ArrowCursor = LoadCursor(IntPtr.Zero, IDC_ARROW);
#endif

    public void AttachPlatformView(object? platformView)
    {
        _platformView = platformView;
        if (platformView != null)
        {
            _protectedCursorProp = platformView.GetType().GetProperty(
                "ProtectedCursor",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
    }

    public void SetResizeCursor(bool active)
    {
#if WINDOWS
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                if (_platformView != null && _protectedCursorProp != null)
                {
                    var cursor = active
                        ? Microsoft.UI.Input.InputSystemCursor.Create(Microsoft.UI.Input.InputSystemCursorShape.SizeWestEast)
                        : null;
                    _protectedCursorProp.SetValue(_platformView, cursor);
                }

                // Force immediate OS cursor update so WebView2 never lags by one mouse-move
                SetCursor(active ? SizeWeCursor : ArrowCursor);
            }
            catch
            {
                // Ignore if platform view is tearing down
            }
        });
#endif
    }
}
