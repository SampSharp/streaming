namespace SampSharp.Entities.Extensions.Streaming;

internal readonly record struct StreamCandidate<T>(T Item, float Distance) where T : StreamedComponent
{
    // Higher priority first, then nearest first.
    public static readonly Comparison<StreamCandidate<T>> Order = static (a, b) =>
    {
        var priority = b.Item.Priority.CompareTo(a.Item.Priority);
        return priority != 0 ? priority : a.Distance.CompareTo(b.Distance);
    };

    // Drops the candidates of which the item is already streamed in. A lambda would allocate on every update.
    public static void RemoveStreamed<THandle>(List<StreamCandidate<T>> candidates, Dictionary<T, THandle> streamed)
    {
        var kept = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            if (!streamed.ContainsKey(candidates[i].Item))
            {
                candidates[kept++] = candidates[i];
            }
        }

        candidates.RemoveRange(kept, candidates.Count - kept);
    }

    // Keeps the best candidates, in no particular order. This is much cheaper than sorting all of them when there are
    // far more than the limit.
    public static void KeepBest(List<StreamCandidate<T>> candidates, int count)
    {
        if (candidates.Count <= count)
        {
            return;
        }

        var low = 0;
        var high = candidates.Count - 1;

        // Quickselect: split around a pivot and continue with the part which contains the boundary.
        while (low < high)
        {
            var pivot = candidates[low + ((high - low) / 2)];
            var i = low;
            var j = high;

            while (i <= j)
            {
                while (Order(candidates[i], pivot) < 0)
                {
                    i++;
                }

                while (Order(candidates[j], pivot) > 0)
                {
                    j--;
                }

                if (i <= j)
                {
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                    i++;
                    j--;
                }
            }

            if (count <= j)
            {
                high = j;
            }
            else if (count >= i)
            {
                low = i;
            }
            else
            {
                break;
            }
        }

        candidates.RemoveRange(count, candidates.Count - count);
    }
}
