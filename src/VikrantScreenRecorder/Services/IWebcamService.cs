using System;
using System.Collections.Generic;

namespace VikrantScreenRecorder.Services;

public class WebcamDeviceInfo
{
    public string Name { get; set; } = string.Empty;
    public string DevicePath { get; set; } = string.Empty;

    public override string ToString() => Name;
}

public interface IWebcamService : IDisposable
{
    IReadOnlyList<WebcamDeviceInfo> GetWebcamDevices();
    bool HasWebcams();
}
