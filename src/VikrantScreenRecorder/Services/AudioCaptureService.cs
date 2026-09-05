using System;
using System.Collections.Generic;
using System.Timers;
using NAudio.CoreAudioApi;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public class AudioCaptureService : IAudioCaptureService
{
    private readonly MMDeviceEnumerator _deviceEnumerator;
    private System.Timers.Timer? _meterTimer;
    private MMDevice? _currentRenderDevice;
    private MMDevice? _currentCaptureDevice;

    public event Action<float>? SystemAudioPeakChanged;
    public event Action<float>? MicrophonePeakChanged;

    public AudioCaptureService()
    {
        _deviceEnumerator = new MMDeviceEnumerator();
    }

    public IReadOnlyList<AudioDeviceInfo> GetPlaybackDevices()
    {
        var list = new List<AudioDeviceInfo>();
        try
        {
            var defaultDevice = GetDefaultRenderDevice();
            var devices = _deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            foreach (var device in devices)
            {
                list.Add(new AudioDeviceInfo
                {
                    Id = device.ID,
                    Name = device.FriendlyName,
                    IsDefault = defaultDevice != null && device.ID == defaultDevice.ID,
                    IsInput = false
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AudioCaptureService] Error enumerating playback devices: {ex.Message}");
        }
        return list;
    }

    public IReadOnlyList<AudioDeviceInfo> GetRecordingDevices()
    {
        var list = new List<AudioDeviceInfo>();
        try
        {
            var defaultDevice = GetDefaultCaptureDevice();
            var devices = _deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            foreach (var device in devices)
            {
                list.Add(new AudioDeviceInfo
                {
                    Id = device.ID,
                    Name = device.FriendlyName,
                    IsDefault = defaultDevice != null && device.ID == defaultDevice.ID,
                    IsInput = true
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AudioCaptureService] Error enumerating capture devices: {ex.Message}");
        }
        return list;
    }

    public MMDevice? GetDefaultRenderDevice()
    {
        try
        {
            return _deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        }
        catch
        {
            return null;
        }
    }

    public MMDevice? GetDefaultCaptureDevice()
    {
        try
        {
            return _deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
        }
        catch
        {
            return null;
        }
    }

    public void StartMonitoring()
    {
        StopMonitoring();

        try
        {
            _currentRenderDevice = GetDefaultRenderDevice();
            _currentCaptureDevice = GetDefaultCaptureDevice();
        }
        catch { }

        _meterTimer = new System.Timers.Timer(40); // 25 Hz updates
        _meterTimer.Elapsed += (s, e) =>
        {
            try
            {
                float sysPeak = 0f;
                if (_currentRenderDevice != null)
                {
                    sysPeak = _currentRenderDevice.AudioMeterInformation.MasterPeakValue;
                }
                SystemAudioPeakChanged?.Invoke(Math.Clamp(sysPeak, 0f, 1f));
            }
            catch { }

            try
            {
                float micPeak = 0f;
                if (_currentCaptureDevice != null)
                {
                    micPeak = _currentCaptureDevice.AudioMeterInformation.MasterPeakValue;
                }
                MicrophonePeakChanged?.Invoke(Math.Clamp(micPeak, 0f, 1f));
            }
            catch { }
        };
        _meterTimer.Start();
    }

    public void StopMonitoring()
    {
        if (_meterTimer != null)
        {
            _meterTimer.Stop();
            _meterTimer.Dispose();
            _meterTimer = null;
        }
    }

    public void Dispose()
    {
        StopMonitoring();
        _deviceEnumerator.Dispose();
    }
}
