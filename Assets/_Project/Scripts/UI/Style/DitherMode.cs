namespace Echoes.Style
{
    // Dither patterns of Style E (spec 7.3). Values are the shader's _Mode; don't renumber.
    // Sizes are CSS background-size in reference px (1280x720): "Checker2" = 1 px cells, "Checker4" = 2 px cells.
    public enum DitherMode
    {
        Solid = 0,    // player (now), spikes, lamp head
        Checker2 = 1, // echo, last loop (50%)
        Checker4 = 2, // echo, 2 loops ago; walls/floors fill; lamp cone (50%)
        Dots6 = 3,    // echo, 3+ loops ago (2x2 dot per 6x6, 11%)
        Dots9 = 4,    // unused by echoes (spec 7.3 has three ages); still used by the ending fill (2x2 dot per 9x9, 5%)
        Stripes = 5,  // striped floor: diagonal "\" stripes, 4 on / 12 period along x+y (33%)
    }
}
