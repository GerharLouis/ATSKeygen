using System.IO;
using System.Text.Json;

namespace ATSKeygen.Services
{
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "ATS Solutions";
        public bool UseSsl { get; set; } = true;
    }

    public class SmtpSettingsService
    {
        private readonly string _path;
        private SmtpSettings _settings;

        public SmtpSettingsService()
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ATSKeygen");
            Directory.CreateDirectory(folder);
            _path = Path.Combine(folder, "smtp.json");
            _settings = Load();
        }

        public SmtpSettings Settings => _settings;

        public void Save(SmtpSettings settings)
        {
            _settings = settings;
            File.WriteAllText(_path,
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }

        private SmtpSettings Load()
        {
            if (!File.Exists(_path)) return new SmtpSettings();
            try { return JsonSerializer.Deserialize<SmtpSettings>(File.ReadAllText(_path)) ?? new SmtpSettings(); }
            catch { return new SmtpSettings(); }
        }
    }
}
