namespace ThreadPulse;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		UserAppTheme = AppTheme.Dark;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var nav = new NavigationPage(new MainPage())
		{
			BarBackgroundColor = Color.FromArgb("#0B1020"),
			BarTextColor = Colors.White,
		};
		return new Window(nav) { Title = "ThreadPulse" };
	}
}
