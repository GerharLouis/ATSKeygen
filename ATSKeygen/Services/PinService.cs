using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ATSKeygen.Services;

public class PinService
{
    private readonly string _pinFilePath;

    public PinService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ATSKeygen");
        Directory.CreateDirectory(folder);
        _pinFilePath = Path.Combine(folder, "pin.dat");
    }

    public bool IsEnabled => File.Exists(_pinFilePath);

    public void Set(string pin)
        => File.WriteAllText(_pinFilePath, Hash(pin));

    public bool Verify(string pin)
    {
        if (!IsEnabled) return true;
        return File.ReadAllText(_pinFilePath).Trim() == Hash(pin);
    }

    public void Clear()
    {
        if (File.Exists(_pinFilePath))
            File.Delete(_pinFilePath);
    }

    private static string Hash(string pin)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pin)));
}
