using System;
using System.Collections.Generic;
using DnD4e.Core.Rules;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Returns queued values in order; fails if a value is outside the requested range or the queue runs out.</summary>
    public sealed class ScriptedRandomProvider : IRandomProvider
    {
        private readonly Queue<int> _values;

        public ScriptedRandomProvider(params int[] values)
        {
            _values = new Queue<int>(values);
        }

        public int Remaining => _values.Count;

        public int NextInclusive(int minInclusive, int maxInclusive)
        {
            if (_values.Count == 0) throw new InvalidOperationException("Scripted random values exhausted.");
            int v = _values.Dequeue();
            if (v < minInclusive || v > maxInclusive)
                throw new InvalidOperationException($"Scripted value {v} outside [{minInclusive}, {maxInclusive}].");
            return v;
        }
    }
}
