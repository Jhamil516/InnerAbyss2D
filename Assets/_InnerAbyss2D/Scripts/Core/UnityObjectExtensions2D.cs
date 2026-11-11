using UnityEngine;

/// <summary>
/// Safe get-or-add. Never use `GetComponent<T>() ?? AddComponent<T>()`: in the Editor a missing
/// built-in component returns a "fake null" object that C# null-coalescing treats as non-null.
/// </summary>
public static class UnityObjectExtensions2D
{
    public static T GetOrAdd<T>(GameObject target) where T : Component =>
        target.TryGetComponent(out T existing) ? existing : target.AddComponent<T>();
}
