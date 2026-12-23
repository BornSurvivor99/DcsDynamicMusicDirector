namespace MusicEngine.Models.Analysis;

/// <summary>What the song sounds like</summary>
public sealed record ClapEmbeddings
{
    public required string Model { get; init; } // embeddings from different models can't be compared

    public required double WindowSeconds { get; init; } // window x starts at x * WindowSeconds

    public required int Windows { get; init; }

    public required int Dimensions { get; init; }

    public required string Vectors { get; init; } // base64 of little-endian floats
}
