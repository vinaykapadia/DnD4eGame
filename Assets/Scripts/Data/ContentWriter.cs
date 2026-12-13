using System;
using System.Collections;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace DnD4e.Data
{
    /// <summary>
    /// Writes content as tidy JSON that <see cref="ContentLoader"/> reads back: camelCase names, enums as strings, and
    /// no nulls, empty lists, zeros or false flags (the loader restores those defaults).
    /// </summary>
    public static class ContentWriter
    {
        public static JsonSerializerSettings Settings { get; } = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented,
            ContractResolver = new TidyResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            Converters = { new StringEnumConverter() },
        };

        public static string Serialize(object value) => JsonConvert.SerializeObject(value, Settings) + "\n";

        private sealed class TidyResolver : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
            {
                var prop = base.CreateProperty(member, memberSerialization);
                var type = prop.PropertyType;
                if (type == null) return prop;
                if (typeof(IEnumerable).IsAssignableFrom(type) && type != typeof(string))
                    prop.ShouldSerialize = o => prop.ValueProvider.GetValue(o) is IEnumerable e && e.GetEnumerator().MoveNext();
                else if (type == typeof(bool) || type == typeof(int) || type == typeof(double))
                    prop.ShouldSerialize = o => !Equals(prop.ValueProvider.GetValue(o), Activator.CreateInstance(type));
                return prop;
            }
        }
    }
}
