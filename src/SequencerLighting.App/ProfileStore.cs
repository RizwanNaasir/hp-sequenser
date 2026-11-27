using SequencerLighting.Core;

namespace SequencerLighting.App;

/// <summary>Loads and saves the profile in %APPDATA%\SequencerLighting\profile.json.</summary>
internal static class ProfileStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SequencerLighting");

    private static readonly string FilePath = Path.Combine(Folder, "profile.json");

    public static LightingProfile Load()
    {
        try
        {
            return File.Exists(FilePath) ? LightingProfile.FromJson(File.ReadAllText(FilePath)) : new LightingProfile();
        }
        catch (Exception)
        {
            // A damaged file should not stop the app; start from defaults.
            return new LightingProfile();
        }
    }

    public static void Save(LightingProfile profile)
    {
        Directory.CreateDirectory(Folder);
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, profile.ToJson());
        File.Move(temp, FilePath, overwrite: true);
    }
}
