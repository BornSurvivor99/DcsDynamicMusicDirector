namespace MusicEngine.Models.Analysis;

/// <summary>What the song sounds like</summary>
public sealed record ClapEmbeddings(
    string Model, // embeddings from different models can't be compared
    double WindowSeconds, // window x starts at x * WindowSeconds
    int Windows,
    int Dimensions,
    string Vectors); // base64 of little-endian floats
