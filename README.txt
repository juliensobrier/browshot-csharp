Browshot C# library
================================


Browshot (http://www.browshot.com/) is a web service to easily make screenshots of web pages in any screen size, as any device: iPhone, iPad, Android, Nook, PC, etc. Browshot has full Flash, JavaScript, CSS, & HTML5 support.


The latest API version is detailed at https://browshot.com/api/documentation. Browshot follows the API documentation very closely: the function names are similar to the URLs used (screenshot/create becomes ScreenshotCreate(), instance/list becomes IinstanceList(), etc.), the request arguments are exactly the same, etc.


The library version matches closely the API version it handles: browshot 1.0.0 is the first release for the API 1.0, browshot 1.1.1 is the second release for the API 1.1, etc.


Browshot can handle most the API updates within the same major version, e.g. browshot 1.0.0 should be compatible with the API 1.1 or 1.2.


The source code can be found on github at https://github.com/juliensobrier/browshot-csharp
The documentation can be generated fonm the source code with Doxygen, or viewed at http://juliensobrier.github.com/browshot-csharp/


== browshot-cmd.exe ==

You can take screenshots from the command line on Windows with browshot-cmd.exe. You can download the latest release at https://github.com/juliensobrier/browshot-csharp/releases/ (browshot-cmd.zip).

The full documentation is available at https://browshot.com/api/command-line/windows


== NOTES ==

This is the very first release of the C# library. Documentation is missing, take a look at the unit tests to understand how to use the library.

The API calls return Dictionary<string, Object>. This will likely change to stronger types in future releases.

== API 1.32 ==

Pass capture options to ScreenshotCreate in its existing Hashtable argument.

    var client = new BrowshotClient(Environment.GetEnvironmentVariable("BROWSHOT_API_KEY"));
    var screenshot = client.ScreenshotCreate("https://example.com/", new Hashtable
    {
        { "instance_id", 373 }, { "pdf", 1 }, { "pdf_format", "a4" },
        { "pdf_margin", "10mm" }, { "device_scale", 2 }, { "hide_ads", 1 }
    });

This requests a PDF and a retina screenshot from Chrome in France. Use
ScreenshotInfo to check the returned screenshot ID until status is "finished",
then download the file.

    byte[] pdf = client.ScreenshotPdf(id);
    string saved = client.ScreenshotPdfFile(id, "example.pdf");

For a recording, set video=1 when creating the screenshot. Use video_format to
request webm (default), mp4, or gif. For example, this records a five-second
animated GIF at half the viewport dimensions.

    var recording = client.ScreenshotCreate("https://example.com/", new Hashtable
    {
        { "instance_id", 373 }, { "video", 1 }, { "video_format", "gif" },
        { "video_duration", 5 }, { "video_scale", 0.5 }
    });

After the recording is finished, retrieve the bytes or save them directly.

    byte[] video = client.ScreenshotVideo(id);
    string savedVideo = client.ScreenshotVideoFile(id, "example.gif");

The download methods return null when the artifact is unavailable. The file
helpers use the path supplied by the caller and return that path on success or
null if the download or write fails. An MP4 request can produce WebM when MP4
encoding is unavailable. The client preserves the returned bytes.

PDF options include pdf_format (letter, a4, legal), pdf_background,
pdf_one_page, pdf_landscape, pdf_margin, and pdf_margin_top, pdf_margin_bottom,
pdf_margin_left, and pdf_margin_right. Video options include video_duration
(1 to 30 seconds), video_quality (0 to 63), video_fps (1 to 30), and
video_scale (0.1 to 1). GIF uses 20 fps.

Choose a country through instance_id. The IDs below are ordered Chrome,
Firefox, iPhone 12, and Samsung S20.

    France          373  374  375  376
    India           377  378  379  380
    Finland         381  382  383  384
    United Kingdom  385  386  387  388

Each of these instances costs one credit before options. PDF adds one credit.
Recording adds one credit for every started five seconds of requested duration.
PDF and video require a paid Chrome-based instance. Video requires device scale
1. Retina and ad blocking add no credits, and downloads are free.

== TESTS ==

Run the MSTest tests in the Tests project. Set BROWSHOT_API_KEY to enable live
tests. Use BROWSHOT_SCREENSHOT_ID for an owned, finished screenshot and
BROWSHOT_PDF_ID, BROWSHOT_WEBM_ID, BROWSHOT_MP4_ID, and BROWSHOT_GIF_ID for
finished captures with those artifacts. Use disposable captures for the
optional hosting, sharing, and deletion tests. Those tests require separate
BROWSHOT_HOST_ID, BROWSHOT_SHARE_ID, and BROWSHOT_DELETE_ID values.
