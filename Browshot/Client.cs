using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Web;
using System.Web.Script.Serialization;
using System.Collections;
using System.IO;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

using System.Diagnostics;


/*! \mainpage browshot-csharp is a free and open-source library for the Browshot API.
 * <p>You need to get a free API key at https://browshot.com/ to use this library.</p>
 * <p>For examples on how to use the library, take a look at the unit tests.</p>
 * <p>Before you use this library, please take a look at the API documentation 
 * at http://browshot.com/api/documentation.<br /></p>
 * <p>The source code can be found at https://github.com/juliensobrier/browshot-csharp. Patches are welcome!/p>
 * <p>Implementations for Perl, Python, Ruby and PHP are available at https://browshot.com/api/libraries. 
 * Announcements about the API and the libraries are on our blog at http://blog.browshot.com/
 * <p>The latest documentation for borwshot-csharp can be found at http://juliensobrier.github.com/browshot-csharp/</p>
 * */

namespace Browshot
{
    /// <summary>
    /// c# client to interact with the Browshot API. See https://browshot.com/api/documentation for information about the API.
    /// </summary>
    public class BrowshotClient
    {
        private Version version = new Version(2,0,1);

        #region /// @name Constructors

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="key">API Key</param>
        public BrowshotClient(string key)
            :this(key, false) {}

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="key">API Key</param>
        /// <param name="debug">Debug flag</param>
        public BrowshotClient(string key, bool debug)
            :this(key, debug, null) {}

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="key">API Key</param>
        /// <param name="debug">Debug flag (not used curently)</param>
        /// <param name="baseUrl">Change URL to conect to he Browshot API</param>
        public BrowshotClient(string key, bool debug, string baseUrl)
        {
            this.Key = key;
            this.Debug = debug;
            this.BaseUrl = baseUrl;
        }


        #endregion


        #region /// @name Properties

        private string key = String.Empty;
        /// <summary>
        /// API key
        /// </summary>
        public string Key
        {
            get
            {
                return this.key;
            }

            set
            {
                this.key = value;
            }
        }

        private const string DefaultBaseUrl = "https://api.browshot.com/api/v2/";
        private string baseUrl;
        private bool automaticVersion;
        /// <summary>
        /// Base url of the Browshot API.
        /// </summary>
        public string BaseUrl
        {
            get
            {
                return this.baseUrl;
            }

            set
            {
                this.automaticVersion = value == null;
                this.baseUrl = value ?? DefaultBaseUrl;
            }
        }



        private bool debug = false;
        /// <summary>
        /// Debug flag (not used currently)
        /// </summary>
        public bool Debug
        {
            get
            {
                return this.debug;
            }

            set
            {
                this.debug = value;
            }
        }

        #endregion


        #region /// @name Version

        /// <summary>
        /// API version managed by this library.
        /// </summary>
        public Version APIVersion
        {
            get
            {
                return new Version(this.version.Major, this.version.Minor);
            }
        }

        #endregion


        #region /// @name Screenshot API

        /// <summary>
        /// Request a screenshot. See http://browshot.com/api/documentation#screenshot_create for the response format
        /// </summary>
        /// <param name="url">URL of the website to create a screenshot of.</param>
        /// <param name="arguments">See http://browshot.com/api/documentation#screenshot_create for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public  Dictionary<string, object> ScreenshotCreate(string url, Hashtable arguments = null)
        {
            if(arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            if (arguments.ContainsKey("url"))
                throw new Exception("URL cannot be added to the list of arguments");
            if(url == null || url == String.Empty)
                throw new Exception("URL is invalid");

            arguments.Add("url", url);

            return  (Dictionary<string, object>)Reply("screenshot/create", arguments);
        }


        /// <summary>
        /// Get information about a screenshot requested previously. See http://browshot.com/api/documentation#screenshot_info for the response format.
        /// </summary>
        /// <param name="id">Screenshot ID</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> ScreenshotInfo(int id)
        {
            return ScreenshotInfo((long)id);
        }

        public Dictionary<string, object> ScreenshotInfo(long id, Hashtable arguments = null)
        {
            if (id == 0)
                throw new Exception("ID is invalid");

            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return (Dictionary<string, object>)Reply("screenshot/info", arguments);
        }

        /// <summary>
        /// Get details about screenshots requested. See http://browshot.com/api/documentation#screenshot_list for the response format.
        /// </summary>
        /// <param name="limit">Number of screenshots to list.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> ScreenshotList(int limit = 100, Hashtable arguments = null)
        {
            if (limit < 0 || limit > 1000)
                throw new Exception("limit is invalid (0 to 1000)");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            arguments.Add("limit", limit);

            return (Dictionary<string, object>)Reply("screenshot/list", arguments);
        }

        /// <summary>
        /// Search for screenshots matching the requested URL.
        /// </summary>
        public Dictionary<string, object> ScreenshotSearch(string url, Hashtable arguments = null)
        {
            if (String.IsNullOrWhiteSpace(url))
                throw new ArgumentException("URL is required", "url");

            arguments = CopyArguments(arguments);
            arguments["url"] = url;
            return (Dictionary<string, object>)Reply("screenshot/search", arguments);
        }

        /// <summary>
        /// Retrieve the rendered HTML of a screenshot requested with html=1.
        /// Returns null when the HTML cannot be retrieved.
        /// </summary>
        public string ScreenshotHtml(long id, Hashtable arguments = null)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException("id");

            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            try
            {
                string errorBody;
                using (HttpWebResponse response = GetResponse("screenshot/html", arguments, null, out errorBody))
                {
                    string type = (response.ContentType ?? String.Empty).Split(';')[0];
                    if (response.StatusCode != HttpStatusCode.OK ||
                        !String.Equals(type, "text/html", StringComparison.OrdinalIgnoreCase))
                        return null;

                    using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                        return reader.ReadToEnd();
                }
            }
            catch (WebException error)
            {
                if (error.Response != null)
                    error.Response.Close();
                DebugInfo("HTML download failed: " + error.Status);
                return null;
            }
            catch (IOException error)
            {
                DebugInfo("HTML download failed: " + error.Message);
                return null;
            }
        }

        /// <summary>
        /// Host a screenshot or thumbnail. See http://browshot.com/api/documentation#screenshot_host for the response format.
        /// </summary>
        /// <param name="id">Screenshot ID</param>
        /// <param name="arguments">See http://browshot.com/api/documentation#screenshot_host for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> ScreenshotHost(int id, Hashtable arguments)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            if (arguments.ContainsKey("id"))
                throw new Exception("ID can be added in the list of arguments");

            arguments.Add("id", id);


            return (Dictionary<string, object>)Reply("screenshot/host", arguments);
        }

        /// <summary>
        /// Retrieve the screenshot, or a thumbnail. See http://browshot.com/api/documentation#screenshot_thumbnail for the response format.
        /// </summary>
        /// <param name="id">Screenshot ID</param>
        /// <param name="arguments">See http://browshot.com/api/documentation#screenshot_thumbnail for the full list of possible arguments.</param>
        /// <returns>Thumbnail bitmap</returns>
        public Image Thumbnail(int id, Hashtable arguments)
        {
            return Thumbnail((long)id, arguments);
        }

        public Image Thumbnail(long id, Hashtable arguments = null)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            if (arguments.ContainsKey("id"))
                throw new Exception("ID can be added in the list of arguments");

            arguments.Add("id", id);


            Image image = null;
            HttpWebResponse response;
            try
            {
                string errorBody;
                response = GetResponse("screenshot/thumbnail", arguments, null, out errorBody);
            }
            catch(System.Net.WebException e)
            {
                this.DebugInfo(e.Message);
                return null;
            }

            if (response.StatusCode == HttpStatusCode.OK)
            {
                using (Stream responseStream = response.GetResponseStream())
                {
                    //Do not close the stream, this creates an error when saving a JPEG file
                    MemoryStream memoryStream = new MemoryStream();
                    byte[] buffer = new byte[4096];
                    int bytesRead;
                    do
                    {
                        bytesRead = responseStream.Read(buffer, 0, buffer.Length);
                        memoryStream.Write(buffer, 0, bytesRead);
                    } while (bytesRead != 0);

                    image = Image.FromStream(memoryStream);
                }
            }

            return image;
        }

        /// <summary>
        /// Download the PDF generated by a finished screenshot requested with pdf=1.
        /// </summary>
        /// <param name="id">Screenshot ID.</param>
        /// <returns>The PDF bytes, or null if the download fails.</returns>
        public byte[] ScreenshotPdf(long id)
        {
            return DownloadArtifact("screenshot/pdf", id, "application/pdf");
        }

        /// <summary>
        /// Download the WebM, MP4 or GIF generated by a finished screenshot requested with video=1.
        /// </summary>
        /// <param name="id">Screenshot ID.</param>
        /// <returns>The video bytes, or null if the download fails.</returns>
        public byte[] ScreenshotVideo(long id)
        {
            return DownloadArtifact("screenshot/video", id, "video/webm", "video/mp4", "image/gif");
        }

        /// <summary>
        /// Download a PDF and save it to the specified local file.
        /// </summary>
        /// <param name="id">Screenshot ID.</param>
        /// <param name="file">Destination file path.</param>
        /// <returns>The destination path, or null if the download or write fails.</returns>
        public string ScreenshotPdfFile(long id, string file)
        {
            return SaveArtifact(file, () => ScreenshotPdf(id));
        }

        /// <summary>
        /// Download a video and save it to the specified local file.
        /// An MP4 request can produce WebM. The destination extension is used as supplied.
        /// </summary>
        /// <param name="id">Screenshot ID.</param>
        /// <param name="file">Destination file path.</param>
        /// <returns>The destination path, or null if the download or write fails.</returns>
        public string ScreenshotVideoFile(long id, string file)
        {
            return SaveArtifact(file, () => ScreenshotVideo(id));
        }


        /// <summary>
        /// Share a screenshot. See http://browshot.com/api/documentation#screenshot_share for the response format.
        /// </summary>
        /// <param name="id">Screenshot ID</param>
        /// <param name="arguments">See http://browshot.com/api/documentation#screenshot_share for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> ScreenshotShare(int id, Hashtable arguments)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            if (arguments.ContainsKey("id"))
                throw new Exception("ID can be added in the list of arguments");

            arguments.Add("id", id);


            return (Dictionary<string, object>)Reply("screenshot/share", arguments);
        }

        /// <summary>
        /// Delete details of a screenshot. See http://browshot.com/api/documentation#screenshot_delete for the response format.
        /// </summary>
        /// <param name="id">Screenshot ID</param>
        /// <param name="arguments">See http://browshot.com/api/documentation#screenshot_delete for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> ScreenshotDelete(int id, Hashtable arguments)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            if (arguments.ContainsKey("id"))
                throw new Exception("ID can be added in the list of arguments");
 
            arguments.Add("id", id);


            return (Dictionary<string, object>)Reply("screenshot/delete", arguments);
        }

        #endregion

        #region /// @name Account API

        /// <summary>
        /// Return information about the user account. See http://browshot.com/api/documentation#account_info for the response format.
        /// </summary>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> AccountInfo()
        {
            return (Dictionary<string, object>)Reply("account/info", new Hashtable());
        }


        #endregion

        #region /// @name Instance API

        /// <summary>
        /// Return the list of instances as a hash reference. See http://browshot.com/api/documentation#instance_list for the response format.
        /// </summary>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> InstanceList()
        {
            return (Dictionary<string, object>)Reply("instance/list", new Hashtable());
        }

        /// <summary>
        /// Return the details of an instance. See http://browshot.com/api/documentation#instance_info for the response format.
        /// </summary>
        /// <param name="id">Instance ID</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> InstanceInfo(int id)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            Hashtable arguments = new Hashtable();
            arguments.Add("id", id);

            return (Dictionary<string, object>)Reply("instance/info", arguments);
        }

        /// <summary>
        /// Create a private instance. See http://browshot.com/api/documentation#instance_create for the response format.
        /// </summary>
        /// <param name="arguments">See http://browshot.com/api/documentation#instance_create for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> InstanceCreate(Hashtable arguments)
        {
            if (arguments == null)
                throw new Exception("Arguments are invalid");

            return (Dictionary<string, object>)Reply("instance/create", arguments);
        }

        #endregion

        #region /// @name Browser API

        /// <summary>
        /// Return the list of browsers as a hash reference. See http://browshot.com/api/documentation#browser_list for the response format.
        /// </summary>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> BrowserList()
        {
            return (Dictionary<string, object>)Reply("browser/list", new Hashtable());
        }

        /// <summary>
        /// Return the details of a browser. See http://browshot.com/api/documentation#browser_info for the response format.
        /// </summary>
        /// <param name="id">Browser ID</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> BrowserInfo(int id)
        {
            if (id <= 0)
                throw new Exception("ID is invalid");

            Hashtable arguments = new Hashtable();
            arguments.Add("id", id);

            return (Dictionary<string, object>)Reply("browser/info", arguments);
        }

        /// <summary>
        /// Create a custom browser. See http://browshot.com/api/documentation#browser_create for the response format.
        /// </summary>
        /// <param name="arguments">See http://browshot.com/api/documentation#browser_create for the full list of possible arguments.</param>
        /// <returns>JSON output</returns>
        public Dictionary<string, object> BrowserCreate(Hashtable arguments)
        {
            if (arguments == null)
                throw new Exception("Arguments are invalid");

            return (Dictionary<string, object>)Reply("browser/create", arguments);
        }

        #endregion

        #region /// @name Simple API

        /// <summary>
        /// Retrieve a screenshot in one function. 
        /// Note: by default, screenshots are cached for 24 hours. You can tune this value with the cache=X parameter.
        /// </summary>
        /// <param name="url">URL of the website to create a screenshot of.</param>
        /// <param name="arguments">>See http://browshot.com/api/documentation#screenshot_create for the full list of possible arguments.</param>
        /// <returns>Thumbnail image</returns>
        public Image Simple(string url, Hashtable arguments = null)
        {
            if(url == String.Empty || url == null)
                throw new Exception("URL is missing");

            if (arguments == null)
                arguments = new Hashtable();
            else
                arguments = new Hashtable(arguments);

            arguments.Add("url", url);

            string errorBody;
            HttpWebResponse response = GetResponse("simple", arguments, null, out errorBody);

            Image image = null;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                using (Stream responseStream = response.GetResponseStream())
                {
                    //Do not close the stream, this creates an error when saving a JPEG file
                    MemoryStream memoryStream = new MemoryStream();
                    byte[] buffer = new byte[4096];
                    int bytesRead;
                    do
                    {
                        bytesRead = responseStream.Read(buffer, 0, buffer.Length);
                        memoryStream.Write(buffer, 0, bytesRead);
                    } while (bytesRead != 0);

                    image = Image.FromStream(memoryStream);
                }
            }

            return image;
        }

        #endregion

        public Dictionary<string, object> ScreenshotMultiple(Hashtable arguments)
        {
            return (Dictionary<string, object>)Reply("screenshot/multiple", arguments);
        }

        public Dictionary<string, object> CrawlCreate(Hashtable arguments)
        {
            return (Dictionary<string, object>)Reply("crawl/create", arguments);
        }

        public Dictionary<string, object> CrawlInfo(long id, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return (Dictionary<string, object>)Reply("crawl/info", arguments);
        }

        public Dictionary<string, object> BatchCreate(string file, Hashtable arguments = null)
        {
            var boundary = Guid.NewGuid().ToString("N");
            string filename = Path.GetFileName(file).Replace("\r", "").Replace("\n", "").Replace("\"", "");
            var header = Encoding.UTF8.GetBytes("--" + boundary + "\r\n" +
                "Content-Disposition: form-data; name=\"file\"; filename=\"" + filename + "\"\r\n" +
                "Content-Type: text/plain\r\n\r\n");
            var footer = Encoding.UTF8.GetBytes("\r\n--" + boundary + "--\r\n");
            return (Dictionary<string, object>)Reply("batch/create", CopyArguments(arguments), request =>
            {
                using (var upload = File.OpenRead(file))
                {
                    request.Method = "POST";
                    request.ContentType = "multipart/form-data; boundary=" + boundary;
                    request.ContentLength = header.Length + upload.Length + footer.Length;
                    using (Stream stream = request.GetRequestStream())
                    {
                        stream.Write(header, 0, header.Length);
                        upload.CopyTo(stream);
                        stream.Write(footer, 0, footer.Length);
                    }
                }
            });
        }

        public Dictionary<string, object> BatchInfo(long id, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return (Dictionary<string, object>)Reply("batch/info", arguments);
        }

        public Dictionary<string, object> BrowserInfo(string browser, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["browser"] = browser;
            return (Dictionary<string, object>)Reply("browser/info", arguments);
        }

        public Dictionary<string, object> DeviceList(Hashtable arguments = null)
        {
            return (Dictionary<string, object>)Reply("device/list", arguments);
        }

        public Dictionary<string, object> AppList(Hashtable arguments = null)
        {
            return (Dictionary<string, object>)Reply("app/list", arguments);
        }

        public Dictionary<string, object> AppInfo(long id, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return (Dictionary<string, object>)Reply("app/info", arguments);
        }

        public Dictionary<string, object> AppCreate(Hashtable arguments)
        {
            return AppRequest("app/create", arguments);
        }

        public Dictionary<string, object> AppUpdate(long id, Hashtable arguments)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return AppRequest("app/update", arguments);
        }

        public Dictionary<string, object> AppDelete(long id, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return AppRequest("app/delete", arguments);
        }

        public Dictionary<string, object> AppTest(long id, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["id"] = id;
            return AppRequest("app/test", arguments);
        }

        public Dictionary<string, object> AppRun(long screenshotId, IEnumerable<string> apps, Hashtable arguments = null)
        {
            arguments = CopyArguments(arguments);
            arguments["screenshot_id"] = screenshotId;
            arguments["apps"] = new List<string>(apps);
            return AppRequest("app/run", arguments);
        }

        private Dictionary<string, object> AppRequest(string action, Hashtable arguments)
        {
            arguments = CopyArguments(arguments);
            Hashtable query = new Hashtable();
            query["api_version"] = arguments["api_version"];
            arguments.Remove("api_version");
            byte[] body = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(arguments));
            return (Dictionary<string, object>)Reply(action, query, request =>
            {
                request.Method = "POST";
                request.ContentType = "application/json";
                request.ContentLength = body.Length;
                using (Stream stream = request.GetRequestStream())
                    stream.Write(body, 0, body.Length);
            });
        }

        #region /// @name Private methods

        private void DebugInfo(string message)
        {
            if (this.Debug)
                Console.WriteLine(message);
        }

        private byte[] DownloadArtifact(string action, long id, params string[] contentTypes)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException("id");

            try
            {
                string errorBody;
                var arguments = new Hashtable { { "id", id } };
                using (HttpWebResponse response = GetResponse(action, arguments, null, out errorBody))
                {
                    string contentType = (response.ContentType ?? String.Empty).Split(';')[0].Trim();
                    if (response.StatusCode != HttpStatusCode.OK ||
                        !Array.Exists(contentTypes, type => String.Equals(type, contentType, StringComparison.OrdinalIgnoreCase)))
                        return null;

                    using (Stream stream = response.GetResponseStream())
                    using (MemoryStream data = new MemoryStream())
                    {
                        if (stream == null)
                            return null;

                        stream.CopyTo(data);
                        if (data.Length == 0 || (response.ContentLength >= 0 && response.ContentLength != data.Length))
                            return null;

                        return data.ToArray();
                    }
                }
            }
            catch (WebException error)
            {
                if (error.Response != null)
                    error.Response.Close();
                DebugInfo("Artifact download failed: " + error.Status);
                return null;
            }
            catch (IOException error)
            {
                DebugInfo("Artifact download failed: " + error.Message);
                return null;
            }
        }

        private string SaveArtifact(string file, Func<byte[]> download)
        {
            if (String.IsNullOrWhiteSpace(file))
                throw new ArgumentException("A destination file is required", "file");

            byte[] data = download();
            if (data == null)
                return null;

            try
            {
                File.WriteAllBytes(file, data);
                return file;
            }
            catch (IOException error)
            {
                DebugInfo("Artifact write failed: " + error.Message);
                return null;
            }
            catch (UnauthorizedAccessException error)
            {
                DebugInfo("Artifact write failed: " + error.Message);
                return null;
            }
        }

        private static Hashtable CopyArguments(Hashtable arguments)
        {
            return arguments == null ? new Hashtable() : new Hashtable(arguments);
        }

        private string VersionFor(string action, Hashtable arguments)
        {
            string requested = Convert.ToString(arguments["api_version"], CultureInfo.InvariantCulture);
            if (requested == "1" || requested == "2")
                return requested;
            if (!this.automaticVersion)
                return null;
            if (action.StartsWith("instance/", StringComparison.Ordinal) || action == "browser/create" || action == "screenshot/host")
                return "1";

            string id = Convert.ToString(arguments["id"], CultureInfo.InvariantCulture);
            if (action == "browser/info" && id.Length != 0 && id != "40" && id != "42")
                return "1";

            const string legacy = @"^(instance_id|instance_ids|instances|screen|details|ids|hook(_.+)?|hosting(_.+)?|device_name|device_touch|device_mobile|device_landscape|user_agent)$";
            foreach (DictionaryEntry pair in arguments)
            {
                var collection = pair.Value as ICollection;
                if (pair.Value != null && (collection == null || collection.Count != 0) &&
                    Regex.IsMatch(pair.Key.ToString(), legacy))
                    return "1";
            }
            return "2";
        }

        private bool CanFallBack(string action, Hashtable arguments)
        {
            if (!this.automaticVersion || arguments["api_version"] != null || VersionFor(action, arguments) != "2" ||
                Regex.IsMatch(action, @"^(app/|device/|wait$|batch/download$|ping$|simple/)"))
                return false;
            foreach (DictionaryEntry pair in arguments)
            {
                if (pair.Value != null && Regex.IsMatch(pair.Key.ToString(), @"^(browser|country|screen_width|screen_height|mobile|device|profiles|apps(\[.*\])?)$"))
                    return false;
            }
            return true;
        }

        private static bool IsUnavailable(string body)
        {
            try
            {
                var data = new JavaScriptSerializer().DeserializeObject(body) as Dictionary<string, object>;
                object success, error, message;
                return data != null && data.TryGetValue("success", out success) && Object.Equals(success, false) &&
                    data.TryGetValue("error", out error) && Object.Equals(error, "NOT_FOUND") &&
                    data.TryGetValue("message", out message) && Object.Equals(message, "Page not found");
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private HttpWebResponse GetResponse(string action, Hashtable arguments,
            Action<HttpWebRequest> configure, out string errorBody)
        {
            errorBody = null;
            arguments = arguments ?? new Hashtable();
            HttpWebRequest request = HttpWebRequest.CreateHttp(MakeUrl(action, arguments));
            request.UserAgent = "Browshot-sharp " + this.version;
            request.MaximumAutomaticRedirections = 32;
            try
            {
                if (configure != null)
                    configure(request);
                return (HttpWebResponse)request.GetResponse();
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null || response.StatusCode != HttpStatusCode.NotFound ||
                    response.ResponseUri.AbsolutePath != request.RequestUri.AbsolutePath ||
                    !String.Equals((response.ContentType ?? String.Empty).Split(';')[0], "application/json", StringComparison.OrdinalIgnoreCase) ||
                    !CanFallBack(action, arguments))
                    throw;
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    errorBody = reader.ReadToEnd();
                if (!IsUnavailable(errorBody))
                    throw;

                response.Close();
                arguments = CopyArguments(arguments);
                arguments["api_version"] = 1;
                return GetResponse(action, arguments, configure, out errorBody);
            }
        }

        private Object Reply(string action, Hashtable arguments, Action<HttpWebRequest> configure = null)
        {
            HttpWebResponse response;
            string result = null;
            try
            {
                response = GetResponse(action, arguments, configure, out result);
            }
            catch (WebException exception)
            {
                response = exception.Response as HttpWebResponse;
                if (response == null)
                    return GenericError("Invalid server response");
                DebugInfo("Request error: " + response.StatusCode);
            }

            using (response)
            {
                if (result == null)
                {
                    using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                        result = reader.ReadToEnd();
                }
                return new JavaScriptSerializer().DeserializeObject(result);
            }
        }

        public Object GenericError(string message)
        {
            string json = String.Format("{{\"error\" : 1, \"message\": \"{0}\" }}", message); // Need to JSOn encode
 
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            return serializer.DeserializeObject(json);
        }

        public Uri MakeUrl(string action, Hashtable arguments)
        {
            arguments = arguments ?? new Hashtable();
            if (arguments.ContainsKey("key"))
                throw new Exception("Do not add the API key in the parameters");

            string version = VersionFor(action, arguments);
            var builder = new UriBuilder(this.BaseUrl);
            string basePath = builder.Path.TrimEnd('/');
            if (version != null)
                basePath = Regex.Replace(basePath, "/api/v[12]$", "/api/v" + version);
            builder.Path = basePath + "/" + action;

            var query = new StringBuilder();
            AppendQuery(query, "key", this.Key);
            foreach (DictionaryEntry pair in arguments)
            {
                string name = pair.Key.ToString();
                if (name == "api_version" || pair.Value == null)
                    continue;

                string key = name == "urls" ? "url" : name == "instances" ? "instance_id" : name;
                var apps = pair.Value as IDictionary;
                var values = pair.Value as IEnumerable;
                if (key == "apps" && apps != null)
                {
                    foreach (DictionaryEntry app in apps)
                        AppendQuery(query, "apps[" + app.Key + "]", app.Value);
                }
                else if (key == "profiles" && values != null && !(pair.Value is string))
                    AppendQuery(query, key, new JavaScriptSerializer().Serialize(pair.Value));
                else if ((key == "url" || key == "instance_id" || key == "apps") &&
                    values != null && !(pair.Value is string))
                {
                    foreach (object value in values)
                        AppendQuery(query, key, value);
                }
                else
                    AppendQuery(query, key, pair.Value);
            }

            builder.Query = "&" + query;
            DebugInfo(builder.Path);
            return builder.Uri;
        }

        private static void AppendQuery(StringBuilder query, string key, object value)
        {
            if (value == null)
                return;
            if (query.Length > 0)
                query.Append('&');
            query.Append(HttpUtility.UrlEncode(key));
            query.Append('=');
            string item = value is bool ? ((bool)value ? "1" : "0")
                : Convert.ToString(value, CultureInfo.InvariantCulture);
            query.Append(HttpUtility.UrlEncode(item));
        }

        #endregion
    }
}
