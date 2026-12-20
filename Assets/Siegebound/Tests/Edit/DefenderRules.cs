using NUnit.Framework;
namespace Siegebound
{
    public class DefenderRules
    {
        [Test]
        public void WallPreviewAndWaveLock()
        {
            Defender d = new Defender();
            int left = 48 * Battle.Width + 45;
            Assert.IsTrue(d.Plan(Order.Wall, left, left + 6, false));
            Assert.AreEqual(175, d.Price);
            Assert.AreEqual(1500, d.Gold);
            Assert.IsFalse(d.Plan(Order.Wall, left, left + 7, true));
            Assert.AreEqual(0, d.Field.Walls[left]);
            Assert.IsTrue(d.Plan(Order.Wall, left, left + 6, true));
            d.Begin();
            Assert.AreEqual(Phase.Assault, d.State);
            Assert.AreEqual(25, d.Enemies);
            Assert.IsFalse(d.Plan(Order.Tower, left, left, true));
            Assert.AreEqual(1325, d.Gold);
        }
    }
}
