# Multi-Threading in iOS: ThreadPulse

**Tech Mavericks · DWA2101 Assignment 2: Practical Demonstration**

ThreadPulse is a single-screen **.NET MAUI** app that shows why slow work must stay off the
main (UI) thread. It compares **blocking the UI thread** with **`Task.Run` + `async`/`await`**,
and also shows concurrent tasks with `Task.WhenAll`.

A **UI heartbeat** (a spinning ring and a millisecond clock) runs on the main thread. When that
thread is blocked, the ring and the clock stop, and the app measures how long the freeze lasted.

## Demo video

<img src="docs/demo.gif" width="400" alt="ThreadPulse demo: the main-thread freeze, Task.Run with cancellation, parallel tasks and the activity log">

The 45-second demo shows the main-thread freeze, `Task.Run` with cancellation, parallel tasks, and
the thread-labelled activity log. Full-quality version: [demo.mp4](demo.mp4).

## Screenshots

| Blocking the main thread | Background task running | Background task done |
|:---:|:---:|:---:|
| <img src="docs/screenshots/1-main-thread-freeze.png" width="240" alt="Heartbeat showing the UI was frozen for 3.0 seconds"> | <img src="docs/screenshots/2-background-running.png" width="240" alt="Task.Run in progress with thread hand-off from main to worker"> | <img src="docs/screenshots/3-background-done.png" width="240" alt="Task.Run finished, result back on the main thread"> |
| The heartbeat detects a **3,023 ms** freeze | Work runs on **worker #7** while the UI keeps animating | The result returns to **main #1** after `await` |

| Parallel tasks running | Parallel tasks done |
|:---:|:---:|
| <img src="docs/screenshots/4-parallel-running.png" width="240" alt="Three tasks running on three different worker threads"> | <img src="docs/screenshots/5-parallel-done.png" width="240" alt="All three tasks finished in 2.5 seconds"> |
| Three tasks on three worker threads, labelled in the activity log | **2.5 s** in parallel instead of about 6.0 s one after another |

*Screenshots taken from the Android build running in Waydroid. The app's code is the same on iOS.*

## The demos

| Demo | What it shows | Key API |
|------|---------------|---------|
| **Heartbeat** | The main thread draws the UI about 60 times a second; any freeze is measured | `IDispatcherTimer`, `Animation` |
| **1. Main thread** ✗ | 3 s of CPU work on the UI thread freezes the whole app | synchronous call |
| **2. Background** ✓ | The same work off the UI thread, with progress, a main → worker → main hand-off, and cancellation | `Task.Run`, `await`, `IProgress<T>`, `CancellationToken` |
| **3. Concurrency** | Three tasks at once, each updating the UI safely | `Task.WhenAll`, `MainThread.BeginInvokeOnMainThread` |
| **Activity log** | Every event labelled with the thread that ran it | `MainThread.IsMainThread` |

## Run it

The app is in [`ThreadPulse/`](ThreadPulse/). It needs the **.NET 10 SDK** and the MAUI workload.

```bash
cd ThreadPulse
dotnet build -t:Run -f net10.0-ios            # iOS simulator (Mac + Xcode)
dotnet build -t:Run -f net10.0-maccatalyst    # Mac app, no simulator needed
dotnet build -t:Run -f net10.0-android        # Android emulator, device or Waydroid
```

See [`ThreadPulse/README.md`](ThreadPulse/README.md) for Linux/Waydroid setup, a code map, and a
3-minute presenter script.

## Group members

Carl Handy · Shemaine Clarke · Christian Wagner · Romona Jagmohan
