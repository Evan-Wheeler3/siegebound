using NUnit.Framework;
namespace Siegebound
{
    public class FlowTests
    {
        [Test]
        public void GateChangesReachability()
        {
            var b = new Battle(100, Trial.Breach);
            int gate = 48 * Battle.Width + 48;
            Assert.AreEqual(int.MaxValue, b.Cost(0, gate - Battle.Width));
            b.Walls[gate] = 0;
            b.Rebuild();
            Assert.Less(b.Cost(0, gate - Battle.Width), int.MaxValue);
            b.Walls[gate] = 120;
            b.Rebuild();
            Assert.AreEqual(int.MaxValue, b.Cost(0, gate - Battle.Width));
        }
    }
}
