namespace MusicEngine.Services.Matching;

/// <summary>Sums on embeddings (lists of numbers that describe a sound).</summary>
public static class Embeddings
{
    /// <summary>The average sound, or an empty one if there are no vectors.</summary>
    public static float[] Average(IReadOnlyCollection<float[]> vectors)
    {
        return WeightedAverage(vectors, vectors.Select(_ => 1.0));
    }

    /// <summary>The average sound, where a higher weight counts more and a negative one pulls away.</summary>
    public static float[] WeightedAverage(IEnumerable<float[]> vectors, IEnumerable<double> weights)
    {
        float[] sum = [];
        foreach ((float[] vector, double weight) in vectors.Zip(weights))
        {
            if (sum.Length == 0)
            {
                sum = new float[vector.Length];
            }

            for (int i = 0; i < vector.Length; i++)
            {
                sum[i] += (float)(weight * vector[i]);
            }
        }

        return sum;
    }

    /// <summary>How alike two sounds are, from -1 (opposite) to 1 (the same). Nothing is like an empty sound: 0.</summary>
    public static double Similarity(float[] a, float[] b)
    {
        double lengths = Length(a) * Length(b);
        if (lengths == 0)
        {
            return 0; // dividing by it would give NaN
        }

        return Dot(a, b) / lengths;
    }

    private static double Length(float[] vector)
    {
        return Math.Sqrt(Dot(vector, vector));
    }

    private static double Dot(float[] a, float[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }
}
