# ThreadPulse: Multi-Threading in iOS (.NET MAUI)

Practical demonstration for **Tech Mavericks · DWA2101 Assignment 2**:
*"A responsive UI in .NET MAUI: blocking the UI thread vs. using Task.Run with async/await."*

A single-screen app with a **UI heartbeat** (a spinning ring and a millisecond clock) driven by the
main thread. When the main thread is blocked, the ring and clock stop, and the app measures how long
the freeze lasted.

| Card | What it shows | Slide it supports |
|------|---------------|-------------------|
| Heartbeat | Main thread draws the UI; the longest freeze is measured | 4 (UI time budget) |
| Demo 1: Main thread | 3 s of CPU work on the UI thread freezes everything | 4, 12 |
| Demo 2: `Task.Run` + `await` | Same work on a worker thread; progress, thread hand-off (main → worker → main), cancel | 9–12 |
| Demo 3: `Task.WhenAll` | 3 tasks run concurrently; UI updated via `MainThread.BeginInvokeOnMainThread` | 6, 11, 14 |
| Activity log | Every event labelled with the thread that produced it (`main #1`, `worker #7`) | 5 |

## Run it

Requirements: **.NET 10 SDK** + the MAUI workload (`dotnet workload install maui`).
iOS builds need a **Mac with Xcode**.

```bash
# iOS simulator (on a Mac)
dotnet build -t:Run -f net10.0-ios

# Mac Catalyst: runs as a Mac app, no simulator needed
dotnet build -t:Run -f net10.0-maccatalyst

# Android (works on Linux/Windows too, with an emulator or device attached)
dotnet build -t:Run -f net10.0-android
```

On Linux only the Android target is built (Apple workloads don't exist there).

### Linux + Waydroid (tested)

```bash
# .NET 10 SDK lives in ~/.dotnet (Fedora's packaged SDK can't install MAUI workloads)
export DOTNET_ROOT=~/.dotnet PATH=~/.dotnet:$PATH
export TMPDIR=~/.cache/dotnet-tmp   # /tmp is too small for the workload downloads

waydroid show-full-ui                                  # start Waydroid
adb connect $(waydroid status | awk '/IP address/{print $3}'):5555   # accept the prompt in Waydroid

dotnet build -t:Run -f net10.0-android \
  -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:JavaSdkDirectory=$JAVA_HOME
```

Or open the folder in Visual Studio Code with the .NET MAUI extension, or in JetBrains Rider, and pick an iOS simulator.

## Presenter script (~3 minutes)

1. **Point at the heartbeat.** "The ring and the clock are drawn by the main thread, about 60 times a second."
2. **Demo 1.** Tap *Run on main thread*, then tap *Tap test* a few times. The ring and clock stop for 3 s,
   the status turns red ("Frozen for 3.0 s"), and the queued taps all land at once afterwards.
   "This is what users see when we do slow work on the main thread."
3. **Demo 2.** Tap *Run in background*. The ring keeps spinning and *Tap test* still responds.
   Point at the hand-off chips: **START main #1 → WORK worker #N → RESULT main #1**.
   That is `Task.Run` plus `await` returning to the main thread. Run it again and tap *Cancel* halfway.
4. **Demo 3.** Tap *Run 3 tasks in parallel*. Each bar shows a different worker thread. Total ≈ 2.5 s
   instead of 6 s one after another.
5. **Activity log.** Shows which thread did what. Only `main` lines ever touch the UI.

## Code map

- `MainPage.xaml.cs`: all three demos and the heartbeat, with comments
- `PrimeWork.cs`: the "slow work" (counts primes for a fixed time so results look the same on any device)
- `MainPage.xaml`: the UI
