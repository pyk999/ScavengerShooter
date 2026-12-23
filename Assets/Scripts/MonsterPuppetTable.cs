// 兼容占位：怪物已改回整图程序形变，不再使用拆件表（保留空表供旧函数编译）
using System.Collections.Generic;
namespace Scavenger
{
    public static class MonsterPuppetTable
    {
        public static readonly Dictionary<string, float[]> Table = new Dictionary<string, float[]>();
    }
}
