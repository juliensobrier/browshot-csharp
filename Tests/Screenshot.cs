using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Collections.Generic;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Diagnostics;

using Browshot;
using BrowshotClientTests;

namespace Tests
{
    [TestClass]
    public class Screenshot
    {
        private BrowshotClient browshot;

        [TestInitialize]
        public void SetUp()
        {
            browshot = LiveTest.CreateClient();
        }

        #region ScreenshotCreate

        [TestMethod]
        [ExpectedException(typeof(Exception))]
        public void ScreenshotCreateIncomplete()
        {
            browshot.ScreenshotCreate("", null);
        }

        [TestMethod]
        public void ScreenshotCreateGoogle()
        {
            Hashtable arguments = new Hashtable();
            arguments.Add("cache", 8600);
            Dictionary<string, object> result = browshot.ScreenshotCreate("http://www.google.com/", arguments);

            Assert.IsNotNull(result);

            Assert.IsTrue(result.ContainsKey("status"));

            if (result["status"].ToString() == "ok")
            {
                Assert.IsTrue(result.ContainsKey("url"));
                Assert.AreEqual("http://www.google.com/", result["url"].ToString());

                Assert.IsTrue(result.ContainsKey("size"));
                Assert.AreEqual("screen", result["size"].ToString());
            }

            Assert.IsTrue(result.ContainsKey("priority"));
            Assert.IsTrue(int.Parse(result["priority"].ToString()) >= 1);
        }

        #endregion

        [TestMethod]
        public void ScreenshotInfo()
        {
            int id = LiveTest.FixtureId("BROWSHOT_SCREENSHOT_ID");
            Dictionary<string, object> result = browshot.ScreenshotInfo(id);
            Assert.IsNotNull(result);
            Assert.IsTrue(result.ContainsKey("url"));

            Assert.IsTrue(result.ContainsKey("size"));

            Assert.IsTrue(result.ContainsKey("id"));
            Assert.AreEqual(id, int.Parse(result["id"].ToString()));
        }

        [TestMethod]
        public void ScreenshotList()
        {
            Dictionary<string, object> result = browshot.ScreenshotList();

            Assert.IsNotNull(result);
            Assert.IsTrue(result.Count > 0);

            string keyId = String.Empty;
            foreach (string key in result.Keys)
            {
                keyId = key;
                continue;
            }

            Assert.AreNotEqual(String.Empty, keyId);

            /*int id = int.Parse(keyId);
            Assert.AreNotEqual(0, id);*/

            Dictionary<string, object> screenshot = (Dictionary<string, object>)result[keyId];

            Assert.IsTrue(screenshot.ContainsKey("url"));
            Assert.IsTrue(screenshot.ContainsKey("size"));
        }

        [TestMethod]
        public void ScreenshotHost()
        {
            string keyId = LiveTest.FixtureId("BROWSHOT_HOST_ID").ToString();
            Dictionary<string, object> host = browshot.ScreenshotHost(int.Parse(keyId), null);
            Assert.IsTrue( host.ContainsKey("status") );
            //Assert.AreEqual("ok", host["status"].ToString());
        }

        [TestMethod]
        public void Thumbnail()
        {
            int id = LiveTest.FixtureId("BROWSHOT_SCREENSHOT_ID");
            using (Image thumbnail = browshot.Thumbnail(id, null))
            {
                Assert.IsNotNull(thumbnail);
                Assert.IsTrue(thumbnail.Size.Height > 0);
                Assert.IsTrue(thumbnail.Size.Width > 0);
            }
        }

        [TestMethod]
        public void ScreenshotShare()
        {
            string keyId = LiveTest.FixtureId("BROWSHOT_SHARE_ID").ToString();
            Dictionary<string, object> host = browshot.ScreenshotShare(int.Parse(keyId), null);
            Assert.IsTrue(host.ContainsKey("status"));
            Assert.AreEqual("ok", host["status"].ToString());

            Assert.IsTrue(host.ContainsKey("url"));
        }

        [TestMethod]
        public void ScreenshotDelete()
        {
            string keyId = LiveTest.FixtureId("BROWSHOT_DELETE_ID").ToString();
            Dictionary<string, object> host = browshot.ScreenshotDelete(int.Parse(keyId), null);
            Assert.IsTrue(host.ContainsKey("status"));
            Assert.AreEqual("ok", host["status"].ToString());

            Assert.IsTrue(host.ContainsKey("id"));
            Assert.AreEqual(keyId, host["id"].ToString());
        }

    }
}
