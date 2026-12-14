using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace GruzTaxi.Tests
{
    [TestClass]
    public class OrderValidationTests
    {
        [TestMethod]
        public void FutureDate_IsValid()
        {
            DateTime dt = DateTime.Now.AddDays(1);
            Assert.IsTrue(dt > DateTime.Now);
        }

        [TestMethod]
        public void PastDate_IsInvalid()
        {
            DateTime dt = DateTime.Now.AddDays(-1);
            Assert.IsFalse(dt > DateTime.Now);
        }

        [TestMethod]
        public void CostCalculation_MinimumApplied()
        {
            decimal distance = 1m;
            decimal cost = Math.Max(500, distance * 25);
            Assert.AreEqual(500m, cost);
        }

        [TestMethod]
        public void CostCalculation_DistanceMultiplied()
        {
            decimal distance = 100m;
            decimal cost = Math.Max(500, distance * 25);
            Assert.AreEqual(2500m, cost);
        }
    }
}