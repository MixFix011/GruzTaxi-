using Microsoft.VisualStudio.TestTools.UnitTesting;
using GruzTaxi;

namespace GruzTaxi.Tests
{
    [TestClass]
    public class PasswordHelperTests
    {
        [TestMethod]
        public void Hash_ReturnsStringWithColon()
        {
            string hash = PasswordHelper.Hash("test123");
            Assert.IsTrue(hash.Contains(":"));
            Assert.AreEqual(2, hash.Split(':').Length);
        }

        [TestMethod]
        public void Verify_CorrectPassword_ReturnsTrue()
        {
            string hash = PasswordHelper.Hash("test123");
            Assert.IsTrue(PasswordHelper.Verify("test123", hash));
        }

        [TestMethod]
        public void Verify_WrongPassword_ReturnsFalse()
        {
            string hash = PasswordHelper.Hash("test123");
            Assert.IsFalse(PasswordHelper.Verify("wrong", hash));
        }

        [TestMethod]
        public void Hash_TwoCallsForSamePassword_ReturnsDifferentHashes()
        {
            string h1 = PasswordHelper.Hash("test123");
            string h2 = PasswordHelper.Hash("test123");
            Assert.AreNotEqual(h1, h2);  // разные соли
        }
    }
}