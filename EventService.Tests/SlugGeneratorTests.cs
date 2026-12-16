using EventService.Slug;

namespace EventService.Tests;

public class SlugGeneratorTests
{
    [Fact]
    public void Slugify_MatchesMockTransliteration()
    {
        Assert.Equal("elka-i-novyy-god", SlugGenerator.Slugify("Ёлка и Новый год"));
    }

    [Fact]
    public void WithUniqueSuffix_AppendsSequentialNumbers()
    {
        const string baseSlug = "elka-i-novyy-god";

        Assert.Equal(baseSlug, SlugGenerator.WithUniqueSuffix(baseSlug, new[] { "other" }));
        Assert.Equal(baseSlug + "-1", SlugGenerator.WithUniqueSuffix(baseSlug, new[] { baseSlug }));
        Assert.Equal(baseSlug + "-2", SlugGenerator.WithUniqueSuffix(baseSlug, new[] { baseSlug, baseSlug + "-1" }));
    }
}