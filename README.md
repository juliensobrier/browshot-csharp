# Browshot for C#

Browshot captures web pages as screenshots, PDFs, and videos. Use the C# client to select a browser, country, and device, download rendered HTML, or capture multiple URLs in a batch or crawl. API v2 also supports S3 and webhook apps.

## Install

The package targets .NET Framework 4.5 and works with compatible .NET Framework versions. In the Visual Studio Package Manager Console, run:

```powershell
Install-Package Browshot
```

## Take a screenshot

Set `BROWSHOT_API_KEY` to the API key from your Browshot dashboard. `Simple` waits for the capture and returns a `System.Drawing.Image`.

```csharp
using System;
using System.Collections;
using System.Drawing.Imaging;
using Browshot;

static class Program
{
    static void Main()
    {
        var client = new BrowshotClient(Environment.GetEnvironmentVariable("BROWSHOT_API_KEY"));
        var options = new Hashtable
        {
            { "browser", "chrome" },
            { "country", "fr" },
            { "screen_width", 1280 },
            { "screen_height", 720 }
        };

        using (var image = client.Simple("https://example.com/", options))
        {
            if (image == null)
                throw new InvalidOperationException("Browshot did not return an image.");

            image.Save("example.png", ImageFormat.Png);
        }
    }
}
```

For an asynchronous capture, call `ScreenshotCreate` and poll `ScreenshotInfo` with the returned ID until the status is `finished` or `error`. Enable `pdf`, `video`, or `html` when creating the capture, then retrieve the requested outputs with `ScreenshotPdfFile`, `ScreenshotVideoFile`, or `ScreenshotHtml`.

The client selects the API version from the arguments. Capture requests with `instance_id` use v1. Use `browser`, `country`, and either a named `device` or custom viewport settings for v2. See the [API v1 reference](https://browshot.com/api/documentation/) and the [API v2 reference](https://browshot.com/api/documentation-v2/).

## License

The Browshot C# library is distributed under the [MIT License](https://github.com/juliensobrier/browshot-csharp/blob/master/LICENSE).
