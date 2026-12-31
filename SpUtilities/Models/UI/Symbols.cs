namespace SpUtilities.Models.UI
{
    internal enum Symbols : byte
    {
        None,

        [SpriteKey("Mute")] MicMute,
        [SpriteKey("AutoMute")] AutoMute,
        [SpriteKey("Speaker")] Speaker,
        [SpriteKey("pause")] Pause,
        [SpriteKey("play")] Play,
        [SpriteKey("next")] Next,

        [SpriteKey("desktop")] Desktop,
        [SpriteKey("steam")] Steam,
        [SpriteKey("meta")] Meta,

        [SpriteKey("Bar4")] BestPing,
        [SpriteKey("Bar3")] GoodPing,
        [SpriteKey("Bar2")] OkPing,
        [SpriteKey("Bar1")] BadPing,

        [SpriteKey("SpUI")] SpUI,
        [SpriteKey("UI")] UI,
    }
}
