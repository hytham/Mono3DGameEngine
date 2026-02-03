using System;

namespace Mono3DGameEngine.Utils;

/// <summary>
/// Random number generation utilities
/// </summary>
public static class RandomUtils
{
    private static Random _random = new Random();
    
    /// <summary>
    /// Set the random seed
    /// </summary>
    public static void SetSeed(int seed)
    {
        _random = new Random(seed);
    }
    
    /// <summary>
    /// Get a random integer between min (inclusive) and max (exclusive)
    /// </summary>
    public static int Range(int min, int max)
    {
        return _random.Next(min, max);
    }
    
    /// <summary>
    /// Get a random float between min (inclusive) and max (inclusive)
    /// </summary>
    public static float Range(float min, float max)
    {
        return min + (float)_random.NextDouble() * (max - min);
    }
    
    /// <summary>
    /// Get a random float between 0 and 1
    /// </summary>
    public static float Value => (float)_random.NextDouble();
    
    /// <summary>
    /// Get a random boolean value
    /// </summary>
    public static bool Bool => _random.Next(2) == 0;
    
    /// <summary>
    /// Get a random element from an array
    /// </summary>
    public static T Choose<T>(params T[] items)
    {
        if (items.Length == 0)
            throw new ArgumentException("Cannot choose from empty array");
        
        return items[_random.Next(items.Length)];
    }
    
    /// <summary>
    /// Shuffle an array in place
    /// </summary>
    public static void Shuffle<T>(T[] array)
    {
        int n = array.Length;
        for (int i = n - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            T temp = array[i];
            array[i] = array[j];
            array[j] = temp;
        }
    }
}
