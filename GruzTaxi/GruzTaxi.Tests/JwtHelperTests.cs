using Microsoft.VisualStudio.TestTools.UnitTesting;
using GruzTaxi;

namespace GruzTaxi.Tests
{
    [TestClass]
    public class JwtHelperTests
    {
        [TestMethod]
        public void CreateToken_ReturnsThreeParts()
        {
            string token = JwtHelper.CreateToken(1, "test", "Заказчик");
            Assert.AreEqual(3, token.Split('.').Length);
        }

        [TestMethod]
        public void TryValidate_ValidToken_ReturnsTrue()
        {
            string token = JwtHelper.CreateToken(5, "test", "Диспетчер");
            Assert.IsTrue(JwtHelper.TryValidate(token, out int uid, out string role));
            Assert.AreEqual(5, uid);
            Assert.AreEqual("Диспетчер", role);
        }

        [TestMethod]
        public void TryValidate_TamperedToken_ReturnsFalse()
        {
            string token = JwtHelper.CreateToken(5, "test", "Диспетчер");
            Assert.IsFalse(JwtHelper.TryValidate(token + "x", out _, out _));
        }

        [TestMethod]
        public void TryValidate_ExpiredToken_ReturnsFalse()
        {
            string token = JwtHelper.CreateToken(1, "test", "Заказчик", expiresMinutes: -1);
            Assert.IsFalse(JwtHelper.TryValidate(token, out _, out _));
        }
    }
}