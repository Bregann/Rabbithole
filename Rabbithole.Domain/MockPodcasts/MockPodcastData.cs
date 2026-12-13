namespace Rabbithole.Domain.MockPodcasts
{
    /// <summary>A few made-up podcasts for the DEBUG mocks. Episodes are a couple of minutes long so their generated audio stays small</summary>
    public static class MockPodcastData
    {
        public const string FeedHost = "https://feeds.mock.rabbithole";
        public const string MediaHost = "https://media.mock.rabbithole";

        public static readonly MockPodcast[] Podcasts =
        [
            new("long-way-round", "The Long Way Round", "Ada Wren", "Slow travel stories, told by the people who took the scenic route.", "#2B3A55", "#F2C57C",
                ["The ferry that never left", "Walking the old drovers' road", "A week on the night trains", "Lost in the salt marshes", "Lighthouses of the north", "The last bus home", "Following the river to the sea"]),
            new("signal-and-noise", "Signal & Noise", "Kestrel & Vine", "A friendly weekly look at the tech we live with, minus the hype.", "#1F4D45", "#7FE0C9",
                ["Why your router is lying to you", "Self-hosting for the rest of us", "The quiet death of the headphone jack", "Batteries, explained", "Everything is a subscription now", "What happens to old phones"]),
            new("kitchen-table", "Kitchen Table", "Juno Grey", "Recipes, kitchen disasters and the stories behind family dishes.", "#5A2E2E", "#F5A97F",
                ["Sunday roast, settled once and for all", "The great sourdough failure", "Soup for when it's raining", "Grandma's secret ingredient", "Cooking for twelve on one hob"]),
            new("night-shift", "Night Shift", "The Tall Pines", "Conversations with the people who keep things running while everyone sleeps.", "#22223B", "#C9ADA7",
                ["The bakery at 3am", "Air traffic after midnight", "A night on the hospital ward", "Lock keepers and late boats"])
        ];

        public static MockPodcast? FindByFeedUrl(string feedUrl) => Podcasts.FirstOrDefault(x => x.FeedUrl == feedUrl);

        public static int EpisodeSeconds(string slug, int number) => 90 + ((slug.Length * 37 + number * 53) % 150);
    }

    public record MockPodcast(string Slug, string Title, string Author, string Description, string Background, string Glow, string[] EpisodeTitles)
    {
        public string FeedUrl => $"{MockPodcastData.FeedHost}/{Slug}.xml";
        public string ImageUrl => $"{MockPodcastData.MediaHost}/{Slug}.png";
        public string AudioUrl(int number) => $"{MockPodcastData.MediaHost}/{Slug}/{number}.wav";
    }
}
