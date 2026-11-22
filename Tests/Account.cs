using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Collections.Generic;

using Browshot;
using BrowshotClientTests;

namespace Tests
{
    [TestClass]
    public class Account
    {
        private BrowshotClient browshot;

        [TestInitialize]
        public void SetUp()
        {
            browshot = LiveTest.CreateClient();
        }

        [TestMethod]
        public void AccountInfo()
        {
            Dictionary<string, object> info = browshot.AccountInfo();

            Assert.IsNotNull(info);

            Assert.IsTrue(info.ContainsKey("balance"));
            Assert.IsTrue(int.Parse(info["balance"].ToString()) >= 0);

            Assert.IsTrue(info.ContainsKey("private_instances"));
            int privateInstances = Convert.ToInt32(info["private_instances"]);
            Assert.IsTrue(privateInstances == 0 || privateInstances == 1);
        }
    }
}
