public enum GamePhase
{
    Start,        // Pre-game, intro video playing
    ControlRoom,  // Room 1: Computer screens, sensor questions
    Lab,          // Room 2: Research Lab, safety book, questions
    Storage,      // Room 3: Suit, container, capsule, manipulators
    PowerRoom,    // Room 4: Broken capsule exchange
    Win,          // Mission complete
    Fail          // Time ran out
}