using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// <see cref="Thing"/> 的引用相等比较器。
    /// 运行时集合是长期存活的静态/地图缓存，不能使用 <see cref="Thing"/> 默认的 thingIDNumber + def 值比较，
    /// 否则跨读档或对象重建时可能把不同实例误判为同一个。
    /// </summary>
    internal sealed class ThingReferenceComparer : IEqualityComparer<Thing>
    {
        public static readonly ThingReferenceComparer Instance = new ThingReferenceComparer();

        private ThingReferenceComparer()
        {
        }

        public bool Equals(Thing? x, Thing? y)
        {
            return ReferenceEquals(x, y);
        }

        public int GetHashCode(Thing? obj)
        {
            return obj == null ? 0 : RuntimeHelpers.GetHashCode(obj);
        }
    }
}
