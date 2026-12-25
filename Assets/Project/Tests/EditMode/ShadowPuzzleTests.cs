using Nava_sprint.World;
using NUnit.Framework;

namespace Nava_sprint.Tests
{
    public class ShadowPuzzleTests
    {
        [TestCase(0, false, 0)]
        [TestCase(355, false, 5)]
        [TestCase(-725, false, 5)]
        [TestCase(180, false, 180)]
        [TestCase(175, true, 5)]
        [TestCase(-180, true, 0)]
        [TestCase(90, true, 90)]
        public void ErrorIsTheShortestWayToTheAnswer(float angle, bool symmetric, float expected) =>
            Assert.That(ShadowPuzzle.Error(angle, symmetric), Is.EqualTo(expected).Within(0.01f));
    }
}
