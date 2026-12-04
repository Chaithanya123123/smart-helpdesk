using Helpdesk.Application.Ai;

namespace Helpdesk.UnitTests.Ai;

public class TextSimilarityTests
{
    [Fact]
    public void Tokenize_drops_stop_words_and_short_words()
    {
        var tokens = TextSimilarity.Tokenize("The VPN is down on my laptop!");
        Assert.True(tokens.SetEquals(["vpn", "down", "laptop"]));
    }

    [Fact]
    public void Identical_texts_score_one_and_unrelated_score_zero()
    {
        var a = TextSimilarity.Tokenize("vpn disconnects home wifi");
        Assert.Equal(1, TextSimilarity.Jaccard(a, a));
        Assert.Equal(0, TextSimilarity.Jaccard(a, TextSimilarity.Tokenize("printer paper jam")));
    }

    [Fact]
    public void Empty_text_scores_zero()
    {
        Assert.Equal(0, TextSimilarity.Jaccard(new HashSet<string>(), TextSimilarity.Tokenize("vpn")));
    }
}
