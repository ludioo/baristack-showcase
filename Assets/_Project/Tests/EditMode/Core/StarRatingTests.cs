using Baristack.Core.Economy;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class StarRatingTests
    {
        [Test]
        public void For_MovesAtOrBelowPar_ReturnsThree()
        {
            Assert.That(StarRating.For(4, 4), Is.EqualTo(3));
            Assert.That(StarRating.For(3, 4), Is.EqualTo(3));
            Assert.That(StarRating.For(0, 0), Is.EqualTo(3));
        }

        [Test]
        public void For_MovesWithinCeilParTimes1_5_ReturnsTwo()
        {
            // par 4 → ceil(6) = 6
            Assert.That(StarRating.For(5, 4), Is.EqualTo(2));
            Assert.That(StarRating.For(6, 4), Is.EqualTo(2));
            // par 5 → ceil(7.5) = 8
            Assert.That(StarRating.For(8, 5), Is.EqualTo(2));
        }

        [Test]
        public void For_MovesAboveTwoStarCap_ReturnsOne()
        {
            Assert.That(StarRating.For(7, 4), Is.EqualTo(1));
            Assert.That(StarRating.For(9, 5), Is.EqualTo(1));
        }

        [Test]
        public void For_NegativeInputs_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => StarRating.For(-1, 4));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => StarRating.For(4, -1));
        }
    }
}
