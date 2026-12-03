// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using static Defuddle.Tests.YoutubeTranscript.YoutubeTestHelpers;

namespace Defuddle.Tests.YoutubeTranscript;

// "YouTube default audio language (#410)"
public sealed class YoutubeDefaultAudioLanguage410Tests
{
    private const string Url = "https://www.youtube.com/watch?v=example123";

    private static string Html =>
        File.ReadAllText(
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "youtube",
                "issues--410-default-audio.html"
            )
        );

    private sealed record Setup(YoutubeExtractor Extractor, JsonNode PlayerData)
    {
        public JsonObject Renderer =>
            PlayerData["captions"]!["playerCaptionsTracklistRenderer"]!.AsObject();

        public JsonArray CaptionTracks => Renderer["captionTracks"]!.AsArray();

        public JsonArray AudioTracks => Renderer["audioTracks"]!.AsArray();

        public JsonObject Pick() =>
            Extractor.PickCaptionTrack(YoutubeExtractor.GetCaptionTracks(PlayerData), PlayerData)!;

        public string PickLanguage() => (string)Pick()["languageCode"]!;
    }

    private static Setup Create(string? language = null)
    {
        var extractor = CreateExtractor(Html, Url, new ExtractorOptions { Language = language });
        return new Setup(extractor, extractor.GetValidatedPlayerResponse()!);
    }

    private static void Reverse(JsonArray array)
    {
        var items = array.ToList();
        array.Clear();
        foreach (var item in Enumerable.Reverse(items))
        {
            array.Add(item);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Uses_default_Japanese_audio_with_reversed_order(bool reverse)
    {
        var setup = Create();
        if (reverse)
        {
            Reverse(setup.AudioTracks);
            setup.Renderer["defaultAudioTrackIndex"] = JsonNode.Parse("1");
        }

        Assert.Equal("ja", setup.PickLanguage());
    }

    [Fact]
    public void Uses_English_audio_even_when_its_caption_indices_list_Japanese_first()
    {
        var setup = Create();
        setup.Renderer["defaultAudioTrackIndex"] = JsonNode.Parse("1");
        Assert.Equal("en-US", setup.PickLanguage());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Does_not_infer_the_default_audio_from_track_order_without_a_default_index(
        bool reverse
    )
    {
        var setup = Create();
        setup.Renderer.Remove("defaultAudioTrackIndex");
        if (reverse)
        {
            Reverse(setup.AudioTracks);
        }

        Assert.Equal("en-US", setup.PickLanguage());
    }

    [Fact]
    public void Uses_a_single_audio_track_without_a_default_index()
    {
        var setup = Create();
        setup.Renderer.Remove("defaultAudioTrackIndex");
        setup.AudioTracks.RemoveAt(setup.AudioTracks.Count - 1);
        Assert.Equal("ja", setup.PickLanguage());
    }

    [Fact]
    public void Keeps_the_first_audio_tracks_explicit_default_caption_without_a_default_index()
    {
        var setup = Create();
        setup.Renderer.Remove("defaultAudioTrackIndex");
        setup.AudioTracks[0]!["defaultCaptionTrackIndex"] = JsonNode.Parse("1");
        Assert.Equal("ja", setup.PickLanguage());
    }

    [Fact]
    public void Prefers_manual_captions_in_the_default_audio_language()
    {
        var setup = Create();
        setup.CaptionTracks.Add(JsonNode.Parse("""{"languageCode":"ja"}"""));
        Assert.Same(setup.CaptionTracks[2], setup.Pick());
    }

    [Fact]
    public void Matches_regional_audio_languages_before_other_variants()
    {
        var setup = Create();
        setup.AudioTracks[0]!["audioTrackId"] = "en-GB.4";
        setup.CaptionTracks.Add(JsonNode.Parse("""{"languageCode":"en-GB"}"""));
        Assert.Same(setup.CaptionTracks[2], setup.Pick());
    }

    [Fact]
    public void Prefers_a_manual_regional_variant_over_ASR_in_the_exact_audio_language()
    {
        var setup = Create();
        setup.Renderer["captionTracks"] = JsonNode.Parse(
            """[{"languageCode":"en","kind":"asr"},{"languageCode":"en-GB"}]"""
        );
        setup.Renderer["audioTracks"] = JsonNode.Parse(
            """[{"audioTrackId":"en.4","captionTrackIndices":[0,1]}]"""
        );
        Assert.Same(setup.CaptionTracks[1], setup.Pick());
    }

    [Theory]
    [InlineData("audio")]
    [InlineData("renderer")]
    public void Preserves_explicit_default_caption_selection(string location)
    {
        var setup = Create();
        var target = location == "audio" ? setup.AudioTracks[0]!.AsObject() : setup.Renderer;
        target["defaultCaptionTrackIndex"] = JsonNode.Parse("0");
        Assert.Equal("en-US", setup.PickLanguage());
    }

    [Fact]
    public void Uses_the_renderer_default_when_the_audio_default_is_invalid()
    {
        var setup = Create();
        setup.AudioTracks[0]!["defaultCaptionTrackIndex"] = JsonNode.Parse("-1");
        setup.Renderer["defaultCaptionTrackIndex"] = JsonNode.Parse("0");
        Assert.Equal("en-US", setup.PickLanguage());
    }

    [Fact]
    public void Preserves_the_caller_language_override() =>
        Assert.Equal("en-US", Create("en").PickLanguage());

    [Theory]
    [InlineData(null)]
    [InlineData("unknown.4")]
    public void Orders_ASR_tracks_by_associated_caption_indices_without_a_matching_audio_language(
        string? audioTrackId
    )
    {
        var setup = Create();
        var audioTrack = setup.AudioTracks[0]!.AsObject();
        if (audioTrackId == null)
        {
            audioTrack.Remove("audioTrackId");
        }
        else
        {
            audioTrack["audioTrackId"] = audioTrackId;
        }

        audioTrack["captionTrackIndices"] = JsonNode.Parse("""[-1,0.5,99,"0",1,0]""");
        Assert.Equal("ja", setup.PickLanguage());
    }

    [Fact]
    public void Does_not_take_a_translation_from_associated_caption_indices()
    {
        var setup = Create();
        setup.Renderer["captionTracks"] = JsonNode.Parse(
            """[{"languageCode":"ar"},{"languageCode":"en"},{"languageCode":"en","kind":"asr"}]"""
        );
        setup.Renderer["audioTracks"] = JsonNode.Parse("""[{"captionTrackIndices":[0,1,2]}]""");
        Assert.Same(setup.CaptionTracks[1], setup.Pick());
    }

    [Fact]
    public void Ignores_invalid_caption_indices_and_still_uses_audio_language()
    {
        var setup = Create();
        setup.AudioTracks[0]!["defaultCaptionTrackIndex"] = JsonNode.Parse("0.5");
        Assert.Equal("ja", setup.PickLanguage());
    }

    [Fact]
    public void Retains_ASR_fallback_when_audio_metadata_is_absent()
    {
        var setup = Create();
        setup.Renderer.Remove("audioTracks");
        Assert.Equal("en-US", setup.PickLanguage());
    }

    [Theory]
    [InlineData("inline")]
    [InlineData("API")]
    public async Task Extracts_Japanese_transcript_from_the_player_response_fixture(string source)
    {
        var playerResponse = Create().PlayerData.ToJsonString();
        var captionFetches = 0;
        DownloadFetch fetch = (url, _) =>
        {
            // Upstream stubs fetchChapters and fetchPlayerData. Here the fake fetch answers for them.
            if (url.Contains("/youtubei/v1/next"))
            {
                return Task.FromResult(DownloadResponse.Text("{}"));
            }

            if (url.Contains("/youtubei/v1/player"))
            {
                return Task.FromResult(
                    DownloadResponse.Text(source == "API" ? playerResponse : "{}")
                );
            }

            captionFetches++;
            var text = url.Contains("lang=ja")
                ? "これは元の音声です。"
                : "This is the dubbed audio.";
            return Task.FromResult(
                DownloadResponse.Text(
                    $"<transcript><text start=\"0\" dur=\"2\">{text}</text></transcript>"
                )
            );
        };
        var extractor = CreateExtractor(Html, Url, new ExtractorOptions { Fetch = fetch });

        var result = await extractor.ExtractAsync();

        var expected = JsonNode.Parse(
            File.ReadAllText(
                Path.Combine(
                    AppContext.BaseDirectory,
                    "Expected",
                    "youtube",
                    "issues--410-default-audio.json"
                )
            )
        )!;
        Assert.Equal((string)expected["language"]!, result.Variables!["language"]);
        Assert.Equal((string)expected["transcript"]!, result.Variables["transcript"]);
        Assert.Equal(1, captionFetches);
    }
}
