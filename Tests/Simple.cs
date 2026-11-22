using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Collections.Generic;
using System.Collections;
using System.Drawing;
using System.IO;

using Browshot;
using BrowshotClientTests;

namespace Tests
{
    [TestClass]
    public class Simple
    {
        private BrowshotClient browshot;

        [TestInitialize]
        public void SetUp()
        {
            browshot = LiveTest.CreateClient();
        }

        [TestMethod]
        public void TestSimple()
        {
            Image thumbnail = browshot.Simple("http://www.google.com/", null);
            Assert.IsNotNull(thumbnail);
            Assert.IsTrue(thumbnail.Size.Height >= 768, thumbnail.Size.Height.ToString());
            Assert.IsTrue(thumbnail.Size.Width >= 1024, thumbnail.Size.Width.ToString());

            string file = Path.GetTempFileName();
            try
            {
                thumbnail.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                Assert.IsTrue(new FileInfo(file).Length > 0);
            }
            finally
            {
                thumbnail.Dispose();
                File.Delete(file);
            }
        }
    }
}
