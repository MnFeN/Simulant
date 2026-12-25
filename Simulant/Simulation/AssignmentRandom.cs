using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation
{
    /// <summary>从名额池分配点名，可固定自身点名，并按优先级均衡自身在同点名组内的序号。</summary>
    internal static class AssignmentRandom
    {
        /// <summary>
        /// selfMatches 匹配多个名额时，按名额等概率选择自身点名。
        /// 提供从高到低排列的 equalGroupPriority 时，等概率抽取自身在该组内所有可能的序号，
        /// 再从自身前后分别抽取同组队友。各组人数可以不同，最高、最低优先级保持普通抽样。
        /// </summary>
        internal static T[] EqualDraw<T>(IReadOnlyList<T> pool, Random random, int self = -1,
            Predicate<T> selfMatches = null, IReadOnlyList<int> equalGroupPriority = null)
        {
            if (pool == null)
                throw new ArgumentNullException(nameof(pool));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if ((selfMatches != null || equalGroupPriority != null) && (self < 0 || self >= pool.Count))
                throw new ArgumentOutOfRangeException(nameof(self), "自身下标必须位于点名名额池内。");

            var rank = -1;
            if (equalGroupPriority != null)
            {
                if (!equalGroupPriority.OrderBy(slot => slot).SequenceEqual(Enumerable.Range(0, pool.Count)))
                    throw new ArgumentException("优先级必须包含点名池中的每个玩家且不重复。", nameof(equalGroupPriority));
                rank = Array.IndexOf(equalGroupPriority.ToArray(), self);
            }
            var balance = rank > 0 && rank < pool.Count - 1;
            // 全是两人组时沿用先抽高低位、再抽点名的顺序，保持相同种子的分配结果。
            var pairRank = balance && pool.GroupBy(value => value).All(group => group.Count() == 2) ? random.Next(2) : -1;
            var remaining = pool.ToList();
            var result = new T[pool.Count];
            var assigned = new bool[pool.Count];
            if (selfMatches != null || balance)
            {
                var candidates = Enumerable.Range(0, remaining.Count)
                    .Where(index => selfMatches == null || selfMatches(remaining[index])).ToArray();
                if (candidates.Length == 0)
                    throw new InvalidOperationException("点名名额池中没有符合自身要求的点名。");
                var selected = candidates[random.Next(candidates.Length)];
                result[self] = remaining[selected];
                assigned[self] = true;
                remaining.RemoveAt(selected);

                if (balance)
                {
                    // 排在自己前面的同组人数决定自身序号。后面的人不够时，至少要从前面补足差额。
                    var partners = remaining.Count(value => EqualityComparer<T>.Default.Equals(value, result[self]));
                    var minHigher = Math.Max(0, partners - (pool.Count - rank - 1));
                    var maxHigher = Math.Min(partners, rank);
                    var higher = pairRank >= 0 ? pairRank : minHigher + random.Next(maxHigher - minHigher + 1);
                    AssignPartners(equalGroupPriority.Take(rank), higher);
                    AssignPartners(equalGroupPriority.Skip(rank + 1), partners - higher);
                }
            }

            Shuffle(remaining, random);
            var next = 0;
            for (var slot = 0; slot < result.Length; slot++)
                if (!assigned[slot])
                    result[slot] = remaining[next++];
            return result;

            void AssignPartners(IEnumerable<int> slots, int count)
            {
                var available = slots.ToList();
                for (var i = 0; i < count; i++)
                {
                    var index = random.Next(available.Count);
                    var slot = available[index];
                    available.RemoveAt(index);
                    result[slot] = result[self];
                    assigned[slot] = true;
                    remaining.Remove(result[self]);
                }
            }
        }

        /// <summary>返回各项的随机排列，保留原数组的顺序。</summary>
        internal static T[] Shuffled<T>(this Random random, params T[] values)
        {
            var result = values.ToArray();
            Shuffle(result, random);
            return result;
        }

        /// <summary>按传入的随机源就地打乱顺序。</summary>
        internal static void Shuffle<T>(IList<T> values, Random random)
        {
            for (var i = values.Count - 1; i > 0; i--)
            {
                var other = random.Next(i + 1);
                (values[i], values[other]) = (values[other], values[i]);
            }
        }
    }
}
