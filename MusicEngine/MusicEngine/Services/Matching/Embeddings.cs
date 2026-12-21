namespace MusicEngine.Services.Matching;

/// <summary>Small sums on embeddings (lists of numbers that describe a sound).</summary>
public static class Embeddings
{
    /// <summary>The average of the vectors, scaled to length 1, or null if there are none (or they cancel out).</summary>
    public static float[]? Average(IEnumerable<float[]> vectors)
    {
        float[]? sum = null;
        foreach (float[] vector in vectors)
        {
            sum ??= new float[vector.Length];
            for (int i = 0; i < vector.Length; i++)
            {
                sum[i] += vector[i];
            }
        }

        return sum == null ? null : Normalise(sum);
    }

    /// <summary>The vector scaled to length 1, or null if it has no length.</summary>
    public static float[]? Normalise(float[] vector)
    {
        double length = Math.Sqrt(Dot(vector, vector));
        if (length == 0)
        {
            return null; // dividing by it would give NaN
        }

        float[] scaled = new float[vector.Length];
        for (int i = 0; i < vector.Length; i++)
        {
            scaled[i] = (float)(vector[i] / length);
        }

        return scaled;
    }

    /// <summary>For vectors of length 1, how alike they are: -1 to 1.</summary>
    public static double Dot(float[] a, float[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }
}
