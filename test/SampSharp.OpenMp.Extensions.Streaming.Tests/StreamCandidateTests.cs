namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class StreamCandidateTests
{
    [Fact]
    public void KeepBest_should_keep_the_same_items_as_sorting()
    {
        var entities = TestWorld.CreateEntityManager();
        var random = new Random(1);

        for (var run = 0; run < 500; run++)
        {
            var candidates = Enumerable.Range(0, random.Next(0, 60)).Select(_ =>
            {
                var item = new TestItem(default, 1) { Priority = random.Next(3) };
                entities.AddComponent(EntityId.NewEntityId(), item);
                return new StreamCandidate<TestItem>(item, random.Next(10));
            }).ToList();
            var count = random.Next(0, 70);

            var expected = candidates.ToList();
            expected.Sort(StreamCandidate<TestItem>.Order);

            StreamCandidate<TestItem>.KeepBest(candidates, count);

            // Equal candidates are interchangeable, so compare what they are ordered by.
            candidates.Sort(StreamCandidate<TestItem>.Order);
            candidates.Select(x => (x.Item.Priority, x.Distance))
                .ShouldBe(expected.Take(count).Select(x => (x.Item.Priority, x.Distance)));
        }
    }
}
