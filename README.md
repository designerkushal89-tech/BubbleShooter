# Bubble Shooter 3D - Unity mobile game

Portrait mobile game, Unity 6 (6000.3.28f1) aur URP. Scene setup ya prefab nahi chahiye: Play dabate hi game khud scene bana leta hai.

## Chalane ka tarika
1. Unity Hub > Add > Add project from disk > yeh folder chuno.
2. `Assets/Scenes/SampleScene` kholo. Game view mein portrait size chuno (jaise 1080x2400).
3. **Play** dabao.

Controls: ungli ya mouse se drag karke nishana, chhodte hi shot. Neeche tray par chhodo to shot cancel.
Keyboard: Left/Right = nishana, Space = shot, Esc ya P = pause. Android ka back button bhi pause karta hai.

## Android APK
Menu **Bubble Shooter > 2. Android APK banao**. File `Build/BubbleShooter3D.apk` mein banegi.
Play Store par daalne se pehle Project Settings > Player mein company name aur package name badlo (abhi `com.example.bubbleshooter3d` hai).
Input ke liye Active Input Handling "Input Manager (Old)" rakhna zaroori hai. Menu **1. Mobile settings lagao** yeh khud set karta hai.

## Files (Assets/Scripts)
- `Bootstrap.cs` - Play par game start karta hai
- `GameController.cs` - hex grid, shooting, match, boosters, camera
- `GameUI.cs` - touch input, HUD, cards, level map, safe area
- `GameFx.cs` - 3D cannon, beam, stars, glow
- `Art.cs`, `Paint.cs` - backgrounds, mascot, buttons aur icons code se paint hote hain
- `Visuals.cs` - meshes aur materials; `Resources/Shaders/BubbleGloss.shader` - glossy look
- `Levels.cs` - 18 hand-made level + generator (kul 200), `Themes.cs` - 10 themes
- `Sfx.cs` - awaaz; `Resources/Sfx` mein same naam ki file daalo to wahi bajegi
- `Save.cs` - progress PlayerPrefs mein

## Free assets
- Sounds: "Interface Sounds" by Kenney (www.kenney.nl), CC0
- Font: Lilita One, SIL Open Font License (`Resources/Fonts/LilitaOne-OFL.txt`)
