using System.Text.Json;
using Netezos.Encoding;
using Org.BouncyCastle.Asn1.Sec;

namespace Netezos.Contracts
{
    public sealed class KeySchema(MichelinePrim micheline) : Schema(micheline), IFlat
    {
        public override PrimType Prim => PrimType.key;

        internal override void WriteValue(Utf8JsonWriter writer, IMicheline value)
        {
            writer.WriteStringValue(Flatten(value));
        }

        public string Flatten(IMicheline value)
        {
            if (value is MichelineString micheString)
            {
                return micheString.Value;
            }
            else if (value is MichelineBytes micheBytes)
            {
                var prefix = (micheBytes.Value[0], micheBytes.Value.Length) switch
                {
                    (0, 33) => Prefixes.edpk,
                    (1, 34) => Prefixes.sppk,
                    (2, 34) => Prefixes.p2pk,
                    (3, 49) => Prefixes.BLpk,
                    (4, 1313) => Prefixes.mdpk,
                    _ => null
                };

                if (prefix == null)
                    return Hex.Convert(micheBytes.Value);

                var bytes = micheBytes.Value.GetBytes(1, micheBytes.Value.Length - 1);
                return Base58.Convert(bytes, prefix);
            }
            else
            {
                throw FormatException(value);
            }
        }

        protected override IMicheline MapValue(object? value)
        {
            return value switch
            {
                string str => new MichelineString(str),
                byte[] bytes => new MichelineBytes(bytes),
                JsonElement { ValueKind: JsonValueKind.String } json => new MichelineString(json.GetString()!),
                _ => throw MapFailedException("invalid value"),
            };
        }

        public override IMicheline Optimize(IMicheline value)
        {
            if (value is MichelineString micheStr)
            {
                var bytes = Base58.Parse(micheStr.Value, 4);
                byte[] res;

                switch (micheStr.Value[..4])
                {
                    case "edpk":
                        res = new byte[33];
                        res[0] = 0;
                        break;
                    case "sppk":
                        res = new byte[34];
                        res[0] = 1;
                        break;
                    case "p2pk":
                        res = new byte[34];
                        res[0] = 2;
                        break;
                    case "BLpk":
                        res = new byte[49];
                        res[0] = 3;
                        break;
                    case "mdpk":
                        res = new byte[1313];
                        res[0] = 4;
                        break;
                    default:
                        throw FormatException(value);
                }

                bytes.CopyTo(res, 1);
                return new MichelineBytes(res);
            }

            return value;
        }

        internal override SortKey GetSortKey(IMicheline value)
        {
            var bytes = Expect<MichelineBytes>(Optimize(value)).Value;

            // the node compares P256 keys by their raw coordinates rather than by the compressed form
            if (bytes is [2, ..])
            {
                try
                {
                    var point = SecNamedCurves.GetByName("secp256r1").Curve.DecodePoint(bytes[1..]).Normalize();
                    return SortKey.Bytes([2, .. point.XCoord.GetEncoded(), .. point.YCoord.GetEncoded()]);
                }
                catch (Exception ex) when (ex is not System.FormatException)
                {
                    throw FormatException(value);
                }
            }

            return SortKey.Bytes(bytes);
        }
    }
}
