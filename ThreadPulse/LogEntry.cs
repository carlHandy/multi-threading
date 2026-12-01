namespace ThreadPulse;

/// <summary>One line in the on-screen activity log.</summary>
public record LogEntry(string Time, string Thread, string Message, Color Accent);
