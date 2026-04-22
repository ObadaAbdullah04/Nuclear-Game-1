# Nuclear Science Competition - Project Documentation

## Project Overview
This is a Unity-based 2D educational game developed for the "Nuclear Science Competition". The game features an event-driven architecture and a modular system design to handle complex gameplay elements like interactive objectives, a question/quiz system, and narrative sequences.

### Core Technologies
- **Unity Version:** 2022.3.62f3
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Input System:** Unity Input System (New)
- **UI:** TextMesh Pro, Unity UI (uGUI)
- **Dialogue:** Integrated Dialogue Editor
- **Architecture:** Event-driven using a custom `EventBus` for decoupling systems.

## Project Structure
The project follows a structured organization within the `Assets/_Game` directory:

- **`_Game/Scripts/`**: Main source code.
  - **`Core/`**: Fundamental classes like `EventBus`, `GameEvents`, and interfaces.
  - **`Systems/`**: High-level managers (AudioManager, GameManager, MissionTimer, QuestionSystemUI).
  - **`Player/`**: Modular player logic (Movement, Interaction, Inventory, Health, Animation).
  - **`Data/`**: ScriptableObject definitions for game content (Items, Objectives, Questions, Narrator Lines).
  - **`UI/`**: UI-specific components and controllers.
  - **`Interactables/`**: Logic for world objects the player can interact with.
- **`_Game/Data/`**: Asset instances of ScriptableObjects (The actual game data).
- **`_Game/Prefabs/`**: Reusable game objects.

## Key Systems
### Event Bus
The game uses a centralized `EventBus` (`Assets/_Game/Scripts/Core/EventBus.cs`) to facilitate communication between unrelated systems. Use `GameEvents` to define new event types.

### Question & Objective System
- **QuestionSystemUI**: Manages quiz interactions and validation.
- **ObjectiveUIManager**: Tracks and displays current mission goals.
- **Data Driven**: New questions and objectives are created as ScriptableObjects in the `Data` folders.

### Narrative System
- **NarratorSystem**: Handles voice-overs and subtitles.
- **DialogueBridge**: Connects the Dialogue Editor assets to the game logic.

## Building and Running
### Development Environment
- **Editor**: Unity 2022.3.62f3.
- **IDE**: VS Code (settings and extensions included in `.vscode/`).

### How to Run
1. Open the project in Unity Editor.
2. Open the main scene: `Assets/Scenes/_Game.unity`.
3. Press **Play**.

### Building
- Use the standard Unity Build Settings (**File > Build Settings**).
- Ensure the URP assets in `Assets/Settings/` are correctly assigned in Project Settings.

## Development Conventions
- **Modularity**: Keep player logic separated into specific modules (Movement vs. Inventory).
- **Event-Driven**: Prefer using the `EventBus` for cross-system communication rather than direct references or singletons where possible.
- **Data-First**: Define game content (Items, Questions, etc.) using ScriptableObjects to allow for easy balancing and content creation without code changes.
- **Naming**: Follow standard C# PascalCase for classes and public members. Use camelCase for private fields.
- **UI**: Always use TextMesh Pro for text elements.
