// Small pieces of modern .NET that the shared code uses and .NET Framework lacks.
using System.Collections.Generic;
using System.Linq;

namespace System
{
	public readonly struct Index
	{
		readonly int _value;
		public Index(int value, bool fromEnd = false) => _value = fromEnd ? ~value : value;
		public int GetOffset(int length) => _value < 0 ? length + _value + 1 : _value;
		public static implicit operator Index(int value) => new(value);
	}

	public readonly struct Range
	{
		public Index Start { get; }
		public Index End { get; }
		public Range(Index start, Index end) { Start = start; End = end; }
		public static Range StartAt(Index start) => new(start, new Index(0, true));
		public static Range EndAt(Index end) => new(new Index(0), end);
	}
}

namespace System.Runtime.CompilerServices
{
	static class IsExternalInit { }
}

namespace AllItemsChallenge
{
	static class Polyfills
	{
		public static T MinBy<T>(this IEnumerable<T> source, System.Func<T, int> key) => source.Aggregate((a, b) => key(b) < key(a) ? b : a);

		public static TValue GetValueOrDefault<TKey, TValue>(this Dictionary<TKey, TValue> source, TKey key, TValue fallback = default) =>
			source.TryGetValue(key, out TValue value) ? value : fallback;

		public static bool TryAdd<TKey, TValue>(this Dictionary<TKey, TValue> source, TKey key, TValue value)
		{
			if (source.ContainsKey(key))
				return false;
			source.Add(key, value);
			return true;
		}

		public static bool TryPop<T>(this Stack<T> source, out T value)
		{
			value = source.Count > 0 ? source.Pop() : default;
			return value is not null && !value.Equals(default(T));
		}

		public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
		{
			key = pair.Key;
			value = pair.Value;
		}

		public static bool Contains(this string text, string part, System.StringComparison comparison) => text.IndexOf(part, comparison) >= 0;
	}
}
