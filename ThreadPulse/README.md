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

Or open the folder in Visual Studio Code with the .NET MAUI extension, or in JetBrains Rider, and pick an iOS simulator.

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

## Code map

- `MainPage.xaml.cs`: all three demos and the heartbeat, with comments
- `PrimeWork.cs`: the "slow work" (counts primes for a fixed time so results look the same on any device)
- `MainPage.xaml`: the UI
