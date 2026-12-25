using System.Globalization;
using System.Security;
using Birds3D.Cameos.Plane;
using Microsoft.Win32;

namespace Birds3D.Shell;

/// <summary>Per-user registry settings. Property names double as persisted value names.</summary>
public sealed class Settings
{
    public const float ShortestScene = 0.5f;        // minutes
    public const float LongestScene = 15;
    const float DefaultScene = 2.5f;

    const string KeyName = @"Software\Birds3D";     // below HKEY_CURRENT_USER

    public float MinutesPerScene { get; set; } = DefaultScene;

    /// <summary>0 small, 1 normal, 2 large.</summary>
    public int FlockSize { get; set; } = 1;

    /// <summary>How often a cameo turns up: 0 never, 1 sometimes, 2 often, 3 always.</summary>
    public int Surprises { get; set; } = 1;
    public bool AllMonitors { get; set; } = true;

    /// <summary>Animals as small as they really are, instead of large enough to be seen from afar.</summary>
    public bool RealSizes { get; set; }

    /// <summary>Whether the plane with a banner may come; see <see cref="BannerPlane"/>.</summary>
    public bool Airplane { get; set; } = true;

    /// <summary>What it pulls across the sky.</summary>
    public List<string> BannerMessages { get; set; } = [];

    /// <summary>Persist exclusions so new scenes are enabled by default.</summary>
    public List<string> DisabledScenes { get; set; } = [];

    public float FlockFactor => FlockSize switch { 0 => 0.55f, 2 => 1.6f, _ => 1f };

    public float CameoChance => Surprises switch { 0 => 0f, 1 => 0.45f, 2 => 0.75f, _ => 1f };

    /// <summary>For every scene in which one can fly. Rarer than a cameo, or it would soon be a nuisance.</summary>
    public float PlaneChance => Airplane ? 0.14f : 0;

    /// <summary>Use defaults for missing or invalid values.</summary>
    public static Settings Load()
    {
        var settings = new Settings();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyName);
            if (key != null) settings.ReadFrom(key);
        }
        catch (Exception e) when (IsRegistryProblem(e))
        {
            return new Settings();
        }
        return settings;
    }

    /// <summary>Throws what <see cref="IsRegistryProblem"/> recognizes if Windows does not allow it.</summary>
    public void Save()
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyName);
        // Store fractional minutes as invariant text across locale changes.
        key.SetValue(nameof(MinutesPerScene), MinutesPerScene.ToString(CultureInfo.InvariantCulture));
        key.SetValue(nameof(FlockSize), FlockSize);
        key.SetValue(nameof(Surprises), Surprises);
        key.SetValue(nameof(AllMonitors), AllMonitors ? 1 : 0);
        key.SetValue(nameof(RealSizes), RealSizes ? 1 : 0);
        key.SetValue(nameof(Airplane), Airplane ? 1 : 0);
        key.SetValue(nameof(BannerMessages), BannerMessages.ToArray(), RegistryValueKind.MultiString);
        key.SetValue(nameof(DisabledScenes), DisabledScenes.ToArray(), RegistryValueKind.MultiString);
    }

    public static bool IsRegistryProblem(Exception e) =>
        e is IOException or UnauthorizedAccessException or SecurityException;

    // Ignore registry entries with unexpected types.
    void ReadFrom(RegistryKey key)
    {
        if (key.GetValue(nameof(MinutesPerScene)) is string text
            && float.TryParse(text, CultureInfo.InvariantCulture, out float minutes)
            && float.IsFinite(minutes))
        {
            MinutesPerScene = Math.Clamp(minutes, ShortestScene, LongestScene);
        }
        if (key.GetValue(nameof(FlockSize)) is int size) FlockSize = size;
        if (key.GetValue(nameof(Surprises)) is int surprises) Surprises = surprises;
        if (key.GetValue(nameof(AllMonitors)) is int all) AllMonitors = all != 0;
        if (key.GetValue(nameof(RealSizes)) is int real) RealSizes = real != 0;
        if (key.GetValue(nameof(Airplane)) is int airplane) Airplane = airplane != 0;
        if (key.GetValue(nameof(BannerMessages)) is string[] messages)
            BannerMessages = Cameos.Plane.BannerMessages.Clean(messages);
        if (key.GetValue(nameof(DisabledScenes)) is string[] scenes) DisabledScenes = [.. scenes];
    }
}
