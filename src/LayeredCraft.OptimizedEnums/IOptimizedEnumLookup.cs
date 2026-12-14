#if NET10_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums;

/// <summary>
/// Exposes the generated, reflection-free lookups of an <see cref="OptimizedEnum{TEnum, TValue}"/> to generic code
/// through static abstract members. The source generator adds this interface to every enum when the consuming
/// compilation can see it (the net10.0 runtime asset); netstandard2.0 consumers keep the same lookups as plain static
/// methods without the interface, because static abstract interface members need runtime support netstandard2.0 lacks.
/// </summary>
/// <typeparam name="TSelf">The enum type itself.</typeparam>
/// <typeparam name="TValue">The enum's underlying value type.</typeparam>
public interface IOptimizedEnumLookup<TSelf, TValue>
    where TSelf : class, IOptimizedEnumLookup<TSelf, TValue>
    where TValue : notnull
{
    /// <summary>Finds the member with the given value without throwing.</summary>
    static abstract bool TryFromValue(TValue value, [NotNullWhen(true)] out TSelf? result);

    /// <summary>Finds the member with the given name (ordinal) without throwing.</summary>
    static abstract bool TryFromName(string name, [NotNullWhen(true)] out TSelf? result);
}
#endif
