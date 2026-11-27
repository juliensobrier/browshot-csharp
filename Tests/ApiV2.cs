using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using Browshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrowshotClientTests
{
    [TestClass]
    public class ApiV2
    {
        private const string Url = "https://example.com/?a=1&b=two";

        [TestMethod]
        public void RoutesLegacyWritesAndSharedInfo()
        {
            using (var server = new RoutingServer())
            {
                server.Client.ScreenshotCreate(Url, new Hashtable { { "instance_id", 373 } });
                server.Client.ScreenshotInfo(123);
                server.Client.ScreenshotInfo(123, new Hashtable { { "details", 0 } });
                server.Client.ScreenshotInfo(123, new Hashtable { { "api_version", 1 } });
                CollectionAssert.AreEqual(new[] { "/api/v1/screenshot/create", "/api/v2/screenshot/info",
                    "/api/v1/screenshot/info", "/api/v1/screenshot/info" }, server.Paths());
                Assert.IsNull(HttpUtility.ParseQueryString(server.Queries[1].Query)["details"]);
                Assert.IsNull(HttpUtility.ParseQueryString(server.Queries[3].Query)["api_version"]);
            }
        }

        [TestMethod]
        public void FallsBackOnlyWhenASharedRouteIsUnavailable()
        {
            using (var server = new RoutingServer())
            {
                server.Client.ScreenshotInfo(123, new Hashtable { { "offline", 1 } });
                var missing = server.Client.ScreenshotInfo(124, new Hashtable { { "missing", 1 } });
                Assert.AreEqual("Screenshot or resource not found", missing["message"]);
                server.Client.ScreenshotInfo(125, new Hashtable { { "offline", 1 }, { "api_version", 2 } });
                server.Client.ScreenshotCreate(Url, new Hashtable { { "offline", 1 }, { "country", "fr" } });
                CollectionAssert.AreEqual(new[] { "/api/v2/screenshot/info", "/api/v1/screenshot/info",
                    "/api/v2/screenshot/info", "/api/v2/screenshot/info", "/api/v2/screenshot/create" }, server.Paths());
            }
        }

        [TestMethod]
        public void SearchesAndDownloadsHtmlUsingBothApiVersions()
        {
            using (var server = new RoutingServer())
            {
                server.Client.ScreenshotSearch(Url);
                server.Client.ScreenshotSearch(Url, new Hashtable { { "api_version", 1 } });
                Assert.AreEqual("<p>Example</p>", server.Client.ScreenshotHtml(123));
                Assert.AreEqual("<p>Example</p>", server.Client.ScreenshotHtml(123, new Hashtable { { "api_version", 1 } }));
                Assert.IsNull(server.Client.ScreenshotHtml(124, new Hashtable { { "missing", 1 } }));
                CollectionAssert.AreEqual(new[] { "/api/v2/screenshot/search", "/api/v1/screenshot/search",
                    "/api/v2/screenshot/html", "/api/v1/screenshot/html", "/api/v2/screenshot/html" }, server.Paths());
                Assert.AreEqual(Url, HttpUtility.ParseQueryString(server.Queries[0].Query)["url"]);
            }
        }

        [TestMethod]
        public void SendsProfilesAppDestinationsAndRepeatedUrls()
        {
            using (var server = new RoutingServer())
            {
                string[] urls = { Url, "https://example.net/" };
                var profiles = new[] { new Hashtable { { "browser", "firefox" }, { "country", "fr" } } };
                server.Client.ScreenshotMultiple(new Hashtable
                {
                    { "urls", urls }, { "profiles", profiles }, { "apps", new Hashtable { { "uploads", "shot.png" } } }
                });
                var query = HttpUtility.ParseQueryString(server.Queries[0].Query);
                CollectionAssert.AreEqual(urls, query.GetValues("url"));
                Assert.AreEqual("shot.png", query["apps[uploads]"]);
                Assert.AreEqual(new JavaScriptSerializer().Serialize(profiles), query["profiles"]);
            }
        }

        [TestMethod]
        public void CreatesV2CrawlsAndUploadsBatchesWithoutInstanceIds()
        {
            using (var server = new RoutingServer())
            {
                string file = Path.GetTempFileName();
                try
                {
                    File.WriteAllText(file, Url);
                    server.Client.BatchCreate(file, new Hashtable { { "country", "fr" } });
                    server.Client.CrawlCreate(new Hashtable { { "domain", "example.com" }, { "browser", "firefox" } });
                    CollectionAssert.AreEqual(new[] { "/api/v2/batch/create", "/api/v2/crawl/create" }, server.Paths());
                    StringAssert.Contains(server.Bodies[0], "name=\"file\"");
                    StringAssert.Contains(server.Bodies[0], Url);
                    Assert.IsNull(HttpUtility.ParseQueryString(server.Queries[1].Query)["instance_id"]);
                }
                finally
                {
                    File.Delete(file);
                }
            }
        }

        [TestMethod]
        public void UsesV2AppAndDeviceEndpoints()
        {
            using (var server = new RoutingServer())
            {
                server.Client.DeviceList();
                server.Client.AppList();
                server.Client.AppInfo(37);
                server.Client.AppCreate(new Hashtable { { "type", "webhook" }, { "app_id", "notify" }, { "name", "Notifications" },
                    { "config", new Hashtable { { "url", "https://example.com/capture-events" } } } });
                server.Client.AppUpdate(37, new Hashtable { { "isActive", false } });
                server.Client.AppDelete(37);
                server.Client.AppTest(37);
                server.Client.AppRun(123, new[] { "uploads" });
                CollectionAssert.AreEqual(new[] { "/api/v2/device/list", "/api/v2/app/list", "/api/v2/app/info",
                    "/api/v2/app/create", "/api/v2/app/update", "/api/v2/app/delete", "/api/v2/app/test", "/api/v2/app/run" }, server.Paths());
                var serializer = new JavaScriptSerializer();
                var create = serializer.Deserialize<Dictionary<string, object>>(server.Bodies[3]);
                Assert.AreEqual("https://example.com/capture-events", ((Dictionary<string, object>)create["config"])["url"]);
                var update = serializer.Deserialize<Dictionary<string, object>>(server.Bodies[4]);
                Assert.AreEqual(37, update["id"]);
                Assert.AreEqual(false, update["isActive"]);
                var run = serializer.Deserialize<Dictionary<string, object>>(server.Bodies[7]);
                Assert.AreEqual(123, run["screenshot_id"]);
            }
        }

        [TestMethod]
        public void SimpleFollowsV2WaitAndResultRedirects()
        {
            using (var server = new RoutingServer())
            using (Image image = server.Client.Simple(Url, new Hashtable { { "country", "fr" } }))
            {
                Assert.AreEqual(1, image.Width);
                CollectionAssert.AreEqual(new[] { "/api/v2/simple", "/api/v2/wait", "/api/v2/simple/123" }, server.Paths());
            }
        }

        private sealed class RoutingServer : IDisposable
        {
            private readonly HttpListener listener = new HttpListener();
            private readonly Task task;
            public readonly BrowshotClient Client = new BrowshotClient("test-key");
            public readonly List<Uri> Queries = new List<Uri>();
            public readonly List<string> Bodies = new List<string>();

            internal RoutingServer()
            {
                var socket = new TcpListener(IPAddress.Loopback, 0);
                socket.Start();
                int port = ((IPEndPoint)socket.LocalEndpoint).Port;
                socket.Stop();
                string origin = "http://127.0.0.1:" + port + "/";
                listener.Prefixes.Add(origin);
                listener.Start();
                typeof(BrowshotClient).GetField("baseUrl", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(Client, origin + "api/v2/");
                task = Task.Factory.StartNew(Serve);
            }

            public string[] Paths()
            {
                return Queries.ConvertAll(uri => uri.AbsolutePath).ToArray();
            }

            private void Serve()
            {
                while (listener.IsListening)
                {
                    HttpListenerContext context;
                    try { context = listener.GetContext(); }
                    catch (HttpListenerException) { return; }
                    catch (ObjectDisposedException) { return; }

                    var request = context.Request;
                    Queries.Add(request.Url);
                    using (var reader = new StreamReader(request.InputStream))
                        Bodies.Add(reader.ReadToEnd());
                    Reply(context);
                }
            }

            private static void Reply(HttpListenerContext context)
            {
                var response = context.Response;
                string path = context.Request.Url.AbsolutePath;
                if (path == "/api/v2/simple" || path == "/api/v2/wait")
                {
                    response.StatusCode = 302;
                    response.RedirectLocation = path.EndsWith("/simple") ? "/api/v2/wait" : "simple/123";
                    response.Close();
                    return;
                }

                if (path == "/api/v2/simple/123")
                {
                    using (var bitmap = new Bitmap(1, 1))
                    using (var stream = new MemoryStream())
                    {
                        bitmap.Save(stream, ImageFormat.Png);
                        response.ContentType = "image/png";
                        response.Close(stream.ToArray(), false);
                    }
                    return;
                }

                bool offline = path.StartsWith("/api/v2/") && context.Request.QueryString["offline"] != null;
                bool missing = context.Request.QueryString["missing"] != null;
                if (!offline && !missing && path.EndsWith("/screenshot/html"))
                {
                    response.ContentType = "text/html; charset=utf-8";
                    response.Close(Encoding.UTF8.GetBytes("<p>Example</p>"), false);
                    return;
                }
                response.StatusCode = offline || missing ? 404 : 200;
                response.ContentType = "application/json";
                string body = offline || missing
                    ? "{\"success\":false,\"error\":\"NOT_FOUND\",\"message\":\"" + (offline ? "Page not found" : "Screenshot or resource not found") + "\"}"
                    : "{\"id\":123,\"status\":\"finished\"}";
                response.Close(Encoding.UTF8.GetBytes(body), false);
            }

            public void Dispose()
            {
                listener.Close();
                task.Wait();
            }
        }
    }
}
