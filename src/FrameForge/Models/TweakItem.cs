namespace FrameForge.Models;

public sealed class TweakItem
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Impact { get; init; }
    public bool IsSelected { get; set; }
}
