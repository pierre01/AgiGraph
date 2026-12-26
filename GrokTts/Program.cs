using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public class GrokTtsExample
{
    private const string ApiUrl = "https://api.x.ai/v1/tts";
    private  static string ApiKey = "";          // ← replace
    //private const string VoiceId = "snzvf6imnec8";     // Pierre Custom Voice ID
    //private const string VoiceId = "eve";     // Female Voice ID
    private const string VoiceId = "altair";     // Male Voice ID

    public static async Task Main()
    {
        ApiKey = Environment.GetEnvironmentVariable("MY_XAI_API_KEY") ?? string.Empty;
        if(string.IsNullOrEmpty(ApiKey))
        {
            Console.WriteLine("Please set the MY_XAI_API_KEY environment variable.");
            return;
        }
        // Speech tags are kept inline in the embedded text resource.
        using Stream textStream = typeof(GrokTtsExample).Assembly
            .GetManifestResourceStream("GrokTts.Resources.Speech.txt")
            ?? throw new InvalidOperationException("The embedded speech text resource was not found.");
        using var textReader = new StreamReader(textStream, Encoding.UTF8);
        string text = await textReader.ReadToEndAsync();

        await GenerateSpeechAsync(
            text: text,
            outputPath: "speech.mp3",
            speed: 1.0f,          // 0.7 – 1.5, 1.0 = normal
            codec: "mp3",
            bitRate: 192000
        );

        Console.WriteLine("Saved speech.mp3");
    }

    /// <summary>
    /// Generates speech with your custom voice and saves it in the requested audio format.
    /// </summary>
    /// <param name="text">Text to speak. Supports tags: [pause], [long-pause], [laugh], &lt;whisper&gt;...&lt;/whisper&gt;, &lt;slow&gt;...&lt;/slow&gt;, etc.</param>
    /// <param name="outputPath">Destination file path with an extension matching the codec.</param>
    /// <param name="speed">Speech speed multiplier (0.7 – 1.5). Default 1.0.</param>
    /// <param name="sampleRate">44100 or 48000 recommended for video. Default 44100.</param>
    /// <param name="codec">Audio codec, such as mp3 or wav. Default mp3.</param>
    /// <param name="bitRate">MP3 bitrate in bits per second. Default 192000. Ignored for other codecs.</param>
    public static async Task GenerateSpeechAsync(
        string text,
        string outputPath,
        float speed = 1.0f,
        int sampleRate = 44100,
        string codec = "mp3",
        int bitRate = 192000)
    {
        if (speed < 0.7f || speed > 1.5f)
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be between 0.7 and 1.5");

        using var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", ApiKey);

        var outputFormat = new Dictionary<string, object>
        {
            ["codec"] = codec,
            ["sample_rate"] = sampleRate
        };
        if (string.Equals(codec, "mp3", StringComparison.OrdinalIgnoreCase))
            outputFormat["bit_rate"] = bitRate;

        var payload = new
        {
            text,
            voice_id = VoiceId,
            language = "en",
            speed,
            output_format = outputFormat
        };

        string json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await http.PostAsync(ApiUrl, content);
        response.EnsureSuccessStatusCode();

        byte[] audioBytes = await response.Content.ReadAsByteArrayAsync();
        await File.WriteAllBytesAsync(outputPath, audioBytes);
    }
}
