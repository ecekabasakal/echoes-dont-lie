namespace Echoes.Audio
{
    // When the player's "whoops" and landing sounds play (pure C#, no allocations). Step once per fixed step,
    // after the player has moved, with the player's grounded flag, height (tiles) and whether a jump started
    // this step. Sound only: it reads the player and changes nothing.
    //
    //   Whoops: the player left the ground WITHOUT jumping (walked off a ledge, a door opened under them)
    //           and is now at least WhoopsDrop below the height where they left the ground. Once per fall;
    //           a jump during coyote time makes it a jump, not a fall.
    //   Land:   back on the ground after an airborne stretch that started with a jump, or after falling at
    //           least LandMinFall from the stretch's highest point. Small step-downs and the brief gaps when
    //           walking over echo heads are silent.
    // Reset (new loop, death, room load) waits until the player is on the ground again, so the spawn drop
    // and the teleport back to the spawn never make a sound.
    public sealed class FallSoundRule
    {
        public const float WhoopsDrop = 1f;   // tiles below the take-off height
        public const float LandMinFall = 1f;  // tiles from the highest point, for an airborne stretch without a jump

        public enum Cue { None, Whoops, Land }

        bool armed;
        bool airborne;
        bool jumped;
        bool whooped;
        float groundY;
        float peakY;

        public bool IsAirborne => airborne;

        public void Reset()
        {
            armed = false;
            airborne = false;
            jumped = false;
            whooped = false;
        }

        public Cue Step(bool grounded, float y, bool jumpedThisStep)
        {
            if (!armed)
            {
                if (!grounded) return Cue.None;
                armed = true;
                airborne = false;
                groundY = y;
                return Cue.None;
            }

            if (jumpedThisStep)
            {
                if (!airborne)
                {
                    airborne = true;
                    whooped = false;
                    peakY = y;
                }
                jumped = true;
                return Cue.None;
            }

            if (!grounded)
            {
                if (!airborne)
                {
                    airborne = true;
                    jumped = false;
                    whooped = false;
                    peakY = groundY;
                }
                if (y > peakY) peakY = y;
                if (!jumped && !whooped && groundY - y >= WhoopsDrop)
                {
                    whooped = true;
                    return Cue.Whoops;
                }
                return Cue.None;
            }

            groundY = y;
            if (!airborne) return Cue.None;
            airborne = false;
            return jumped || peakY - y >= LandMinFall ? Cue.Land : Cue.None;
        }
    }
}
