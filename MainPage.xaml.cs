using ArchStudio.Services;

namespace ArchStudio;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
		blazorWebView.HandlerChanged += (_, _) =>
		{
			var cursorService = blazorWebView.Handler?.MauiContext?.Services.GetService<NativeCursorService>();
			cursorService?.AttachPlatformView(blazorWebView.Handler?.PlatformView);
		};
	}
}
