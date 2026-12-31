using Windows.Storage.Pickers;
using WinRT.Interop;

namespace ArchStudio.Services;

/// <summary>
/// Native Windows file open/save picker using WinRT StoragePickers for unpackaged win-x64 apps.
/// </summary>
public class WindowsFilePicker
{
    public async Task<string?> PickOpenJsonAsync(string suggestedFileName = "")
    {
        try
        {
            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary
            };
            picker.FileTypeFilter.Add(".json");

            InitializeWindow(picker);
            var file = await picker.PickSingleFileAsync();
            return file?.Path;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FileOpenPicker error: {ex.Message}");
            return null;
        }
    }

    public async Task<string?> PickSaveJsonAsync(string suggestedFileName = "entities.archstudio.json")
    {
        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = suggestedFileName.Replace(".json", "", StringComparison.OrdinalIgnoreCase)
            };
            picker.FileTypeChoices.Add("ArchStudio Schema JSON", new List<string> { ".json" });

            InitializeWindow(picker);
            var file = await picker.PickSaveFileAsync();
            return file?.Path;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FileSavePicker error: {ex.Message}");
            return null;
        }
    }

    private static void InitializeWindow(object picker)
    {
        var hwnd = ((MauiWinUIWindow)Application.Current!.Windows[0].Handler!.PlatformView!).WindowHandle;
        InitializeWithWindow.Initialize(picker, hwnd);
    }
}
