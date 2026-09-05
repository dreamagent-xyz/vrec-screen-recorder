using System;
using System.Collections.Generic;
using DirectShowLib;

namespace VikrantScreenRecorder.Services;

public class WebcamService : IWebcamService
{
    public IReadOnlyList<WebcamDeviceInfo> GetWebcamDevices()
    {
        var list = new List<WebcamDeviceInfo>();
        try
        {
            DsDevice[] devices = DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice);
            foreach (var d in devices)
            {
                list.Add(new WebcamDeviceInfo
                {
                    Name = d.Name,
                    DevicePath = d.DevicePath
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[WebcamService] Error enumerating webcams: {ex.Message}");
        }
        return list;
    }

    public bool HasWebcams()
    {
        return GetWebcamDevices().Count > 0;
    }

    public void Dispose()
    {
    }
}
