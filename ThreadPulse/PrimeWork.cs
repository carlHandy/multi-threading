using System.Diagnostics;

namespace ThreadPulse;

/// <summary>
/// The "slow work" used by every demo: real CPU work (counting prime numbers)
/// that runs for a fixed amount of time, so each run takes the same time on any device.
/// It stands in for anything slow: a download, a database query, decoding an image.
/// </summary>
public static class PrimeWork
{
	public static long CountPrimesFor(TimeSpan duration,
	                                  IProgress<double>? progress = null,
	                                  CancellationToken token = default)
	{
		var sw = Stopwatch.StartNew();
		var nextReport = TimeSpan.Zero;
		long found = 0, candidate = 2;

		while (sw.Elapsed < duration)
		{
			token.ThrowIfCancellationRequested();

			if (IsPrime(candidate)) found++;
			candidate++;

			if (progress is not null && sw.Elapsed >= nextReport)
			{
				progress.Report(sw.Elapsed / duration);
				nextReport += TimeSpan.FromMilliseconds(50);
			}
		}

		progress?.Report(1);
		return found;
	}

	static bool IsPrime(long n)
	{
		if (n < 2) return false;
		if (n % 2 == 0) return n == 2;
		for (long i = 3; i * i <= n; i += 2)
			if (n % i == 0) return false;
		return true;
	}
}
