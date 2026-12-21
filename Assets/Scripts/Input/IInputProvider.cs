using UnityEngine;

/// <summary>
/// One source of player input (Wii Remote + Nunchuk, or keyboard + mouse).
/// Gameplay code only talks to this interface, so the same game logic works
/// with either controller.
/// </summary>
public interface IInputProvider
{
    // Name shown in the debug overlay / on-screen hints.
    string DisplayName { get; }

    // Aim position in screen pixels, bottom-left origin (same as Input.mousePosition).
    Vector2 AimScreenPosition { get; }

    // False when the aim is unavailable (for example: Wii IR pointer lost).
    bool IsAimValid { get; }

    // Drawing the bow.
    bool NockHeld { get; }       // Z held on Nunchuk / left mouse button held
    float DrawAmount { get; }    // 0..1 draw power; on the release frame it still holds the power reached
    bool ReleasePressed { get; } // true for exactly one frame when the arrow should be fired

    bool HoldBreathHeld { get; } // C held on Nunchuk / Shift held

    // Menu / system buttons.
    bool SubmitPressed { get; }     // A / Enter
    bool BackPressed { get; }       // B / Backspace / right mouse click
    bool PausePressed { get; }      // + or Home / Esc
    bool RecalibratePressed { get; } // 1 / R
    Vector2 NavigatePressed { get; } // D-pad / arrow keys or WASD, true only on the frame pressed

    // Reads the current hardware state. Called once per frame by InputRouter.
    void Poll();
}
