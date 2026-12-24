using System.Numerics;

namespace Netezos.Contracts
{
    /// <summary>
    /// Key by which the Tezos node orders values of a comparable type in sets and maps.
    /// </summary>
    abstract class SortKey : IComparable<SortKey>
    {
        public static readonly SortKey Unit = new UnitKey();
        public static readonly SortKey None = new OptionKey(null);
        public static SortKey Bool(bool value) => new BoolKey(value);
        public static SortKey Int(BigInteger value) => new IntKey(value);
        public static SortKey String(string value) => new StringKey(value);
        public static SortKey Bytes(byte[] value) => new BytesKey(value);
        public static SortKey Some(SortKey value) => new OptionKey(value);
        public static SortKey Left(SortKey value) => new OrKey(false, value);
        public static SortKey Right(SortKey value) => new OrKey(true, value);
        public static SortKey Pair(SortKey left, SortKey right) => new PairKey(left, right);

        public int CompareTo(SortKey? other)
        {
            return other is null ? 1 : CompareToSameType(other);
        }

        /// <param name="other">A key produced by the same schema as this one.</param>
        protected abstract int CompareToSameType(SortKey other);

        sealed class UnitKey : SortKey
        {
            protected override int CompareToSameType(SortKey other) => 0;
        }

        sealed class BoolKey(bool value) : SortKey
        {
            readonly bool value = value;

            protected override int CompareToSameType(SortKey other) => value.CompareTo(((BoolKey)other).value);
        }

        sealed class IntKey(BigInteger value) : SortKey
        {
            readonly BigInteger value = value;

            protected override int CompareToSameType(SortKey other) => value.CompareTo(((IntKey)other).value);
        }

        sealed class StringKey(string value) : SortKey
        {
            readonly string value = value;

            // Michelson strings are printable ASCII, so ordinal order is the node's bytewise order
            protected override int CompareToSameType(SortKey other) => string.CompareOrdinal(value, ((StringKey)other).value);
        }

        sealed class BytesKey(byte[] value) : SortKey
        {
            readonly byte[] value = value;

            protected override int CompareToSameType(SortKey other) => value.AsSpan().SequenceCompareTo(((BytesKey)other).value);
        }

        sealed class OptionKey(SortKey? some) : SortKey
        {
            readonly SortKey? some = some;

            protected override int CompareToSameType(SortKey other) => (some, ((OptionKey)other).some) switch
            {
                (null, null) => 0,
                (null, _) => -1,
                (_, null) => 1,
                var (x, y) => x.CompareTo(y)
            };
        }

        sealed class OrKey(bool right, SortKey value) : SortKey
        {
            readonly bool right = right;
            readonly SortKey value = value;

            protected override int CompareToSameType(SortKey other)
            {
                var otherOr = (OrKey)other;
                return right != otherOr.right
                    ? right.CompareTo(otherOr.right)
                    : value.CompareTo(otherOr.value);
            }
        }

        sealed class PairKey(SortKey left, SortKey right) : SortKey
        {
            readonly SortKey left = left;
            readonly SortKey right = right;

            protected override int CompareToSameType(SortKey other)
            {
                var otherPair = (PairKey)other;
                var res = left.CompareTo(otherPair.left);
                return res != 0 ? res : right.CompareTo(otherPair.right);
            }
        }
    }
}
