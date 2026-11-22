using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Browshot;

namespace BrowshotClientTests
{
    [TestClass]
    public class Artifact
    {
        private const long ScreenshotId = 9007199254740991L;
        private static readonly byte[] Pdf = { 37, 80, 68, 70, 45, 0, 128, 255 };
        private static readonly byte[] Webm = { 0x1a, 0x45, 0xdf, 0xa3, 0, 128, 255 };
        private static readonly byte[] Mp4 = { 0, 0, 0, 16, 102, 116, 121, 112, 0, 128, 255 };
        private static readonly byte[] Gif = { 71, 73, 70, 56, 57, 97, 0, 128, 255 };

        [TestMethod]
        public void DownloadsPdfBytesFromTheOwnedScreenshotEndpoint()
        {
            using (var server = new ArtifactResponse(200, "Application/PDF; charset=binary", Pdf))
            {
                CollectionAssert.AreEqual(Pdf, server.Client.ScreenshotPdf(ScreenshotId));
                AssertRequest(server, "pdf");
            }
        }

        [TestMethod]
        public void DownloadsWebmMp4AndGif()
        {
            AssertVideo("video/webm", Webm);
            AssertVideo("video/mp4", Mp4);
            AssertVideo("image/gif", Gif);
        }

        [TestMethod]
        public void SavesBothArtifactsWithoutChangingTheBytes()
        {
            string file = Path.GetTempFileName();
            try
            {
                using (var server = new ArtifactResponse(200, "application/pdf", Pdf))
                {
                    Assert.AreEqual(file, server.Client.ScreenshotPdfFile(ScreenshotId, file));
                    CollectionAssert.AreEqual(Pdf, File.ReadAllBytes(file));
                }

                using (var server = new ArtifactResponse(200, "video/webm", Webm))
                {
                    Assert.AreEqual(file, server.Client.ScreenshotVideoFile(ScreenshotId, file));
                    CollectionAssert.AreEqual(Webm, File.ReadAllBytes(file));
                }
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void RejectsUnexpectedEmptyAndTruncatedResponses()
        {
            using (var server = new ArtifactResponse(200, "application/json", Encoding.UTF8.GetBytes("{}")))
                Assert.IsNull(server.Client.ScreenshotPdf(ScreenshotId));

            using (var server = new ArtifactResponse(200, "application/pdf", new byte[0]))
                Assert.IsNull(server.Client.ScreenshotPdf(ScreenshotId));

            using (var server = new ArtifactResponse(200, "video/webm", Webm, Webm.Length + 1))
                Assert.IsNull(server.Client.ScreenshotVideo(ScreenshotId));
        }

        [TestMethod]
        public void ReturnsNullForDownloadErrorsAndPreservesExistingFile()
        {
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, "existing contents");
                foreach (int status in new[] { 400, 401, 404, 503 })
                {
                    using (var server = new ArtifactResponse(status, "application/json", Encoding.UTF8.GetBytes("{}")))
                        Assert.IsNull(server.Client.ScreenshotVideoFile(ScreenshotId, file));

                    Assert.AreEqual("existing contents", File.ReadAllText(file));
                }
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void ReturnsNullWhenTheDestinationCannotBeWritten()
        {
            string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "capture.pdf");
            using (var server = new ArtifactResponse(200, "application/pdf", Pdf))
                Assert.IsNull(server.Client.ScreenshotPdfFile(ScreenshotId, file));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentOutOfRangeException))]
        public void RejectsAnInvalidScreenshotId()
        {
            new BrowshotClient("test-key").ScreenshotPdf(0);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void RejectsAMissingDestinationFile()
        {
            new BrowshotClient("test-key").ScreenshotVideoFile(ScreenshotId, null);
        }

        [TestMethod]
        public void PassesCaptureOptionsAndEncodesDecimalsInApiFormat()
        {
            var options = new Hashtable
            {
                { "instance_id", 373 }, { "pdf", 1 }, { "pdf_format", "a4" },
                { "pdf_background", 1 }, { "pdf_one_page", 1 }, { "pdf_landscape", 0 },
                { "pdf_margin", "10mm" }, { "pdf_margin_top", "12mm" },
                { "pdf_margin_bottom", "8mm" }, { "pdf_margin_left", "0.5in" },
                { "pdf_margin_right", "0px" }, { "video", 1 }, { "video_format", "mp4" },
                { "video_duration", 5 }, { "video_fps", 24 }, { "video_quality", 30 },
                { "video_scale", 0.5m }, { "device_scale", 1 }, { "hide_ads", 1 }
            };
            const string url = "https://example.com/?a=1&b=two words";
            CultureInfo originalCulture = Thread.CurrentThread.CurrentCulture;

            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                byte[] json = Encoding.UTF8.GetBytes("{\"id\":77,\"status\":\"in_queue\"}");
                using (var server = new ArtifactResponse(200, "application/json", json))
                {
                    Dictionary<string, object> result = server.Client.ScreenshotCreate(url, options);
                    Assert.AreEqual(77, result["id"]);
                    Uri request = server.RequestUri;
                    Assert.AreEqual("/api/v1/screenshot/create", request.AbsolutePath);
                    var query = System.Web.HttpUtility.ParseQueryString(request.Query);
                    Assert.AreEqual(url, query["url"]);
                    Assert.AreEqual("test key&value", query["key"]);
                    foreach (DictionaryEntry option in options)
                        Assert.AreEqual(Convert.ToString(option.Value, CultureInfo.InvariantCulture), query[(string)option.Key]);
                    Assert.IsFalse(options.ContainsKey("url"));
                    Assert.IsFalse(options.ContainsKey("key"));
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = originalCulture;
            }
        }

        private static void AssertVideo(string contentType, byte[] body)
        {
            using (var server = new ArtifactResponse(200, contentType, body))
            {
                CollectionAssert.AreEqual(body, server.Client.ScreenshotVideo(ScreenshotId));
                AssertRequest(server, "video");
            }
        }

        private static void AssertRequest(ArtifactResponse server, string artifact)
        {
            Uri request = server.RequestUri;
            var query = System.Web.HttpUtility.ParseQueryString(request.Query);
            Assert.AreEqual("/api/v1/screenshot/" + artifact, request.AbsolutePath);
            Assert.AreEqual("test key&value", query["key"]);
            Assert.AreEqual(ScreenshotId.ToString(CultureInfo.InvariantCulture), query["id"]);
        }

        private sealed class ArtifactResponse : IDisposable
        {
            private readonly TcpListener listener;
            private readonly Task<Uri> request;

            public ArtifactResponse(int status, string type, byte[] body, int? contentLength = null)
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                string origin = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port;
                Client = new BrowshotClient("test key&value", false, origin + "/api/v1/");
                request = Task.Factory.StartNew(() =>
                {
                    using (TcpClient connection = listener.AcceptTcpClient())
                    using (NetworkStream stream = connection.GetStream())
                    using (var reader = new StreamReader(stream))
                    {
                        stream.ReadTimeout = 5000;
                        string requestLine = reader.ReadLine();
                        string header;
                        do { header = reader.ReadLine(); }
                        while (!String.IsNullOrEmpty(header));

                        string response = String.Format(CultureInfo.InvariantCulture,
                            "HTTP/1.1 {0} Test\r\nContent-Type: {1}\r\nContent-Length: {2}\r\nConnection: close\r\n\r\n",
                            status, type, contentLength ?? body.Length);
                        byte[] headers = Encoding.ASCII.GetBytes(response);
                        stream.Write(headers, 0, headers.Length);
                        stream.Write(body, 0, body.Length);
                        return new Uri(origin + requestLine.Split(' ')[1]);
                    }
                });
            }

            public BrowshotClient Client { get; private set; }

            public Uri RequestUri
            {
                get { return request.Result; }
            }

            public void Dispose()
            {
                listener.Stop();
            }
        }
    }

    [TestClass]
    public class ArtifactLive
    {
        [TestMethod]
        public void DownloadsAndSavesPdf()
        {
            CheckArtifact("PDF", new byte[] { 37, 80, 68, 70, 45 }, 0);
        }

        [TestMethod]
        public void DownloadsAndSavesWebm()
        {
            CheckArtifact("WEBM", new byte[] { 0x1a, 0x45, 0xdf, 0xa3 }, 0);
        }

        [TestMethod]
        public void DownloadsAndSavesMp4()
        {
            CheckArtifact("MP4", Encoding.ASCII.GetBytes("ftyp"), 4);
        }

        [TestMethod]
        public void DownloadsAndSavesGif()
        {
            CheckArtifact("GIF", Encoding.ASCII.GetBytes("GIF8"), 0);
        }

        [TestMethod]
        public void ListsNativeCountryInstancesAtOneCredit()
        {
            BrowshotClient client = LiveTest.CreateClient();
            var instances = (object[])client.InstanceList()["shared"];
            var countries = new[] { "France", "India", "Finland", "United Kingdom" };
            for (int id = 373; id <= 388; id++)
            {
                bool found = false;
                foreach (Dictionary<string, object> instance in instances)
                {
                    if (Convert.ToInt32(instance["id"]) != id)
                        continue;

                    Assert.AreEqual(countries[(id - 373) / 4], instance["country"]);
                    Assert.AreEqual(1, Convert.ToInt32(instance["screenshot_cost"]));
                    found = true;
                    break;
                }
                Assert.IsTrue(found, "Missing native instance " + id);
            }
        }

        [TestMethod]
        public void ReturnsNullForMissingArtifactAndInvalidKey()
        {
            BrowshotClient client = LiveTest.CreateClient();
            Assert.IsNull(client.ScreenshotPdf(1));
            Assert.IsNull(client.ScreenshotVideo(1));

            var invalid = new BrowshotClient("invalid-test-key");
            Assert.IsNull(invalid.ScreenshotPdf(1));
            Assert.IsNull(invalid.ScreenshotVideo(1));
        }

        private static void CheckArtifact(string kind, byte[] signature, int offset)
        {
            BrowshotClient client = LiveTest.CreateClient();
            int id = LiveTest.FixtureId("BROWSHOT_" + kind + "_ID");
            bool isPdf = kind == "PDF";
            Dictionary<string, object> info = client.ScreenshotInfo(id);
            Assert.AreEqual("finished", info["status"]);
            Assert.AreEqual(1, Convert.ToInt32(info[isPdf ? "pdf" : "video"]));
            Assert.IsFalse(String.IsNullOrEmpty((string)info[isPdf ? "pdf_url" : "video_url"]));

            byte[] data = isPdf ? client.ScreenshotPdf(id) : client.ScreenshotVideo(id);
            Assert.IsNotNull(data);
            Assert.IsTrue(data.Length > offset + signature.Length);
            byte[] prefix = new byte[signature.Length];
            Array.Copy(data, offset, prefix, 0, signature.Length);
            CollectionAssert.AreEqual(signature, prefix);

            string file = Path.GetTempFileName();
            try
            {
                Assert.AreEqual(file, isPdf ? client.ScreenshotPdfFile(id, file) : client.ScreenshotVideoFile(id, file));
                CollectionAssert.AreEqual(data, File.ReadAllBytes(file));
            }
            finally
            {
                File.Delete(file);
            }
        }
    }
}
