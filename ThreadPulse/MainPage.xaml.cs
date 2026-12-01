using System.Collections.ObjectModel;
using System.Diagnostics;

namespace ThreadPulse;

public partial class MainPage : ContentPage
{
	static readonly TimeSpan WorkDuration = TimeSpan.FromSeconds(3);

	static readonly Color Green = Color.FromArgb("#34D399");
	static readonly Color Red = Color.FromArgb("#FB7185");
	static readonly Color Purple = Color.FromArgb("#A78BFA");
	static readonly Color Blue = Color.FromArgb("#38BDF8");
	static readonly Color Muted = Color.FromArgb("#94A3B8");

	readonly ObservableCollection<LogEntry> _log = new();
	readonly Stopwatch _clock = Stopwatch.StartNew();

	IDispatcherTimer? _heartbeat;
	TimeSpan _lastTick;
	TimeSpan _detectFrom;
	TimeSpan _statusResetAt;
	TimeSpan _longestFreeze;
	int _taps;
	CancellationTokenSource? _cts;

	public MainPage()
	{
		InitializeComponent();
		BindableLayout.SetItemsSource(LogList, _log);
		AddLog("App started. The main thread draws the UI.", Blue);
	}

	// ─────────────────────────────────────────────────────────────
	// Heartbeat: an animation and a timer that both run on the
	// main thread. If the main thread is blocked, they both stop.
	// ─────────────────────────────────────────────────────────────

	protected override void OnAppearing()
	{
		base.OnAppearing();

		new Animation(v => Ring.Rotation = v, 0, 360)
			.Commit(this, "spin", length: 1200, easing: Easing.Linear, repeat: () => true);

		_lastTick = _clock.Elapsed;
		_detectFrom = _lastTick + TimeSpan.FromSeconds(1.5); // ignore the hitch while the page first loads
		_heartbeat = Dispatcher.CreateTimer();
		_heartbeat.Interval = TimeSpan.FromMilliseconds(16); // ~60 frames per second
		_heartbeat.Tick += OnHeartbeat;
		_heartbeat.Start();
	}

	protected override void OnDisappearing()
	{
		this.AbortAnimation("spin");
		if (_heartbeat is not null)
		{
			_heartbeat.Stop();
			_heartbeat.Tick -= OnHeartbeat;
			_heartbeat = null;
		}
		base.OnDisappearing();
	}

	void OnHeartbeat(object? sender, EventArgs e)
	{
		var now = _clock.Elapsed;
		var gap = now - _lastTick;
		_lastTick = now;

		ClockLabel.Text = DateTime.Now.ToString("HH:mm:ss.fff");

		// The timer should fire every ~16 ms. A big gap means the main thread was busy
		// and could not draw frames. (Gaps over 30 s are the app being in the background.)
		if (now > _detectFrom && gap > TimeSpan.FromMilliseconds(250) && gap < TimeSpan.FromSeconds(30))
		{
			SetStatus($"Frozen for {gap.TotalSeconds:0.0} s", Red);
			_statusResetAt = now + TimeSpan.FromSeconds(3);
			AddLog($"Heartbeat missed: no frames for {gap.TotalMilliseconds:N0} ms", Red);

			if (gap > _longestFreeze)
			{
				_longestFreeze = gap;
				FreezeLabel.Text = $"{gap.TotalMilliseconds:N0} ms";
				FreezeLabel.TextColor = Red;
			}
		}
		else if (_statusResetAt != TimeSpan.Zero && now > _statusResetAt)
		{
			_statusResetAt = TimeSpan.Zero;
			SetStatus("Responsive", Green);
		}
	}

	void OnTapClicked(object? sender, EventArgs e)
	{
		_taps++;
		TapButton.Text = $"Tap test · {_taps}";
	}

	// ─────────────────────────────────────────────────────────────
	// Demo 1: slow work ON the main thread (the wrong way)
	// ─────────────────────────────────────────────────────────────

	async void OnBlockClicked(object? sender, EventArgs e)
	{
		SetEnabled(BlockButton, false);
		ShowResult(BlockResult, "Working on the main thread… try tapping anything.", Muted);
		AddLog("Demo 1: slow work started ON the main thread", Red);

		// Let iOS draw one frame with the message above before we freeze the thread.
		await Task.Delay(100);

		var sw = Stopwatch.StartNew();
		long primes = PrimeWork.CountPrimesFor(WorkDuration); // ✗ blocks the UI thread
		sw.Stop();

		ShowResult(BlockResult,
			$"Found {primes:N0} primes on the {ThreadName()} thread. The screen was frozen for the whole {sw.Elapsed.TotalSeconds:0.0} s.",
			Red);
		AddLog($"Demo 1 finished: {primes:N0} primes", Red);
		SetEnabled(BlockButton, true);
	}

	// ─────────────────────────────────────────────────────────────
	// Demo 2: Task.Run + async/await (the right way)
	// ─────────────────────────────────────────────────────────────

	async void OnBackgroundClicked(object? sender, EventArgs e)
	{
		// A second tap while running cancels the work.
		if (_cts is not null)
		{
			_cts.Cancel();
			return;
		}

		_cts = new CancellationTokenSource();
		var token = _cts.Token;

		BgButton.Text = "Cancel";
		BgResult.IsVisible = false;
		FlowGrid.IsVisible = true;
		FlowStart.Text = ThreadName();
		FlowWork.Text = "…";
		FlowEnd.Text = "…";
		SetProgress(BgFill, 0);
		BgPercent.Text = "0%";
		AddLog("Demo 2: handing the work to Task.Run", Green);

		// Progress<T> captures the main thread here, so its callback always runs on the main thread.
		var progress = new Progress<double>(p =>
		{
			SetProgress(BgFill, p);
			BgPercent.Text = $"{p * 100:0}%";
		});

		try
		{
			var sw = Stopwatch.StartNew();

			long primes = await Task.Run(() =>
			{
				// This lambda runs on a thread-pool (background) thread.
				string worker = ThreadName();
				MainThread.BeginInvokeOnMainThread(() => FlowWork.Text = worker);
				AddLog("Demo 2: counting primes in the background", Green);
				return PrimeWork.CountPrimesFor(WorkDuration, progress, token);
			}, token);

			// After 'await' we are back on the main thread, so updating the UI is safe.
			FlowEnd.Text = ThreadName();
			ShowResult(BgResult,
				$"Found {primes:N0} primes in {sw.Elapsed.TotalSeconds:0.0} s, and the UI kept running the whole time.",
				Green);
			AddLog("Demo 2 finished; result shown on the main thread", Green);
		}
		catch (OperationCanceledException)
		{
			FlowEnd.Text = ThreadName();
			ShowResult(BgResult, "Cancelled. The background task stopped cleanly.", Muted);
			AddLog("Demo 2 cancelled by the user", Muted);
		}
		finally
		{
			_cts?.Dispose();
			_cts = null;
			BgButton.Text = "Run in background";
		}
	}

	// ─────────────────────────────────────────────────────────────
	// Demo 3: several tasks at the same time with Task.WhenAll
	// ─────────────────────────────────────────────────────────────

	async void OnParallelClicked(object? sender, EventArgs e)
	{
		SetEnabled(ParallelButton, false);
		ParallelResult.IsVisible = false;
		AddLog("Demo 3: starting 3 tasks at once", Purple);

		var jobs = new[]
		{
			(Name: "Image",    Duration: TimeSpan.FromSeconds(2.0), Fill: ImageFill,    Info: ImageInfo),
			(Name: "Profile",  Duration: TimeSpan.FromSeconds(1.5), Fill: ProfileFill,  Info: ProfileInfo),
			(Name: "Messages", Duration: TimeSpan.FromSeconds(2.5), Fill: MessagesFill, Info: MessagesInfo),
		};

		foreach (var job in jobs)
		{
			SetProgress(job.Fill, 0);
			job.Info.Text = "queued";
		}

		var sw = Stopwatch.StartNew();
		await Task.WhenAll(jobs.Select(j => RunJob(j.Name, j.Duration, j.Fill, j.Info)));
		sw.Stop();

		double oneAfterAnother = jobs.Sum(j => j.Duration.TotalSeconds);
		ShowResult(ParallelResult,
			$"All 3 finished in {sw.Elapsed.TotalSeconds:0.0} s. One after another would take about {oneAfterAnother:0.0} s.",
			Purple);
		AddLog($"Demo 3 finished in {sw.Elapsed.TotalSeconds:0.0} s", Purple);
		SetEnabled(ParallelButton, true);
	}

	Task RunJob(string name, TimeSpan duration, BoxView fill, Label info) => Task.Run(() =>
	{
		// Background thread: we must not touch the UI directly from here.
		string thread = ThreadName();
		AddLog($"{name} task started", Purple);

		var sw = Stopwatch.StartNew();
		while (sw.Elapsed < duration)
		{
			Thread.Sleep(40); // simulated network / disk wait
			double p = Math.Min(1, sw.Elapsed / duration);

			// Hop back to the main thread for each UI update.
			MainThread.BeginInvokeOnMainThread(() =>
			{
				SetProgress(fill, p);
				info.Text = $"{thread} · {p * 100:0}%";
			});
		}

		MainThread.BeginInvokeOnMainThread(() =>
		{
			SetProgress(fill, 1);
			info.Text = $"{thread} · done ✓";
		});
		AddLog($"{name} task finished", Purple);
	});

	// ─────────────────────────────────────────────────────────────
	// Helpers
	// ─────────────────────────────────────────────────────────────

	/// <summary>"main #1" or "worker #7": which thread is running this code right now.</summary>
	static string ThreadName() =>
		MainThread.IsMainThread
			? $"main #{Environment.CurrentManagedThreadId}"
			: $"worker #{Environment.CurrentManagedThreadId}";

	/// <summary>Safe to call from any thread: the log is only changed on the main thread.</summary>
	void AddLog(string message, Color accent)
	{
		var entry = new LogEntry(DateTime.Now.ToString("HH:mm:ss.f"), ThreadName(), message, accent);

		if (MainThread.IsMainThread)
			Insert(entry);
		else
			MainThread.BeginInvokeOnMainThread(() => Insert(entry));

		void Insert(LogEntry item)
		{
			_log.Insert(0, item);
			while (_log.Count > 8)
				_log.RemoveAt(_log.Count - 1);
		}
	}

	void SetStatus(string text, Color color)
	{
		StatusLabel.Text = text;
		StatusLabel.TextColor = color;
		StatusDot.Fill = new SolidColorBrush(color);
	}

	static void SetProgress(BoxView fill, double value) => fill.ScaleX = Math.Clamp(value, 0, 1);

	static void ShowResult(Label label, string text, Color color)
	{
		label.Text = text;
		label.TextColor = color;
		label.IsVisible = true;
	}

	static void SetEnabled(Button button, bool enabled)
	{
		button.IsEnabled = enabled;
		button.Opacity = enabled ? 1 : 0.5;
	}
}
