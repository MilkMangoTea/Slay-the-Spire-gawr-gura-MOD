using MegaCrit.Sts2.Core.Commands;
using STS2RitsuLib.Audio;

namespace Gura;

internal static class GuraSounds
{
    internal const string FanGeneratedEvent = "event:/sfx/ui/cards/card_movement_B_into_deck";
    internal const string SelectEvent = "event:/gura/select";

    internal static void Register()
    {
        foreach (var cue in new[] { "apex", "beat" })
            VirtualFmodEventRegistry.RegisterOneShot($"event:/gura/{cue}", $"res://Gura/audio/{cue}.wav");

        const string localVoice = "user://GuraVoice/a.mp3";
        VirtualFmodEventRegistry.RegisterOneShot(SelectEvent,
            Godot.FileAccess.FileExists(localVoice) ? localVoice : "res://Gura/audio/beat.wav");

        const string sabaVoice = "user://GuraVoice/saba_rebirth.mp3";
        VirtualFmodEventRegistry.RegisterOneShot("event:/gura/saba_rebirth",
            Godot.FileAccess.FileExists(sabaVoice) ? sabaVoice : "res://Gura/audio/apex.wav");
    }

    internal static void Play(string cue) => SfxCmd.Play($"event:/gura/{cue}");
}
