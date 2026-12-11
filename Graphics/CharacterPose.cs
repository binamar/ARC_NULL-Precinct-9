namespace ArcNull.Graphics;

public enum CharacterId
{
    KaelVance = 0,   // Cyborg Detective
    Bit = 1,         // Digital Best Friend inside the phone
    OfficerLyra = 2, // Tactical Elf Police Officer with arc-taser
    Bram = 3,        // Shrunken Giant (formerly 3m tall)
    Fenris = 4,      // Arcane Werewolf
    Ignis = 5,       // Dragon-Kin
    Vex = 6          // Fallen Angel / Demon Tech-Broker
}

public enum CharacterPose
{
    Idle = 0,
    Serious = 1,
    Smirk = 2,
    Surprised = 3,
    Thinking = 4,
    Action = 5
}

public enum StageSlot
{
    Left = 0,
    Center = 1,
    Right = 2,
    PhoneHolo = 3
}

public enum MotionCue
{
    None = 0,
    Breathing = 1,
    LeanIn = 2,
    Recoil = 3,
    Shock = 4,
    EnterSlide = 5
}
