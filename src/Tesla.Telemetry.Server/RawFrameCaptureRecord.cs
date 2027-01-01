namespace Tesla.Telemetry.Server;

/// <summary>One captured WebSocket frame written by opt-in raw capture.</summary>
internal sealed class RawFrameCaptureRecord
{
    /// <summary>Gets or sets the UTC receive timestamp.</summary>
    public string ReceivedAt { get; set; } = string.Empty;

    /// <summary>Gets or sets the raw frame as base64.</summary>
    public string FrameBase64 { get; set; } = string.Empty;
}
