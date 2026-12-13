using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Registers the platform seed for one or more static hooshvares so the editor can
/// read those defaults without referencing the owning module.
/// </summary>
public interface IPlatformHooshvareSeedSource
{
    IReadOnlyList<PlatformHooshvareSeedSnapshot> GetSnapshots();
}

public class PlatformHooshvareSeedSnapshot
{
    public string Key { get; set; } = string.Empty;

    public PlatformHooshvareSeedDefinition Definition { get; set; } = new();

    public HooshvareSeedTexts? Texts { get; set; }
}
