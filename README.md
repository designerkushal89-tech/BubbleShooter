# Bubble Shooter 3D - Unity mobile game

Portrait mobile game, Unity 6 (6000.3.28f1) aur URP. Scene setup ya prefab nahi chahiye: Play dabate hi game khud sab bana leta hai. Internet ki zaroorat nahi.

## Chalane ka tarika
1. Unity Hub > Add > Add project from disk > yeh folder chuno.
2. `Assets/Scenes/SampleScene` kholo. Game view mein portrait size chuno (jaise 1080x2280).
3. **Play** dabao.

Controls: ungli ya mouse se drag karke nishana, chhodte hi shot. Neeche booster tray par chhodo to shot cancel.
Keyboard: Left/Right = nishana, Space = shot, Esc = pause / back. Android ka back button bhi yahi karta hai.

## Game mein kya hai
- 3200 levels, 5 worlds (har world 20 levels, phir dobara aate hain)
- 5 boosters: Bomb, Rainbow, Lightning, Freeze, Aim Helper
- Skins page: 24 bubble themes aur 19 launchers, player khud chunta hai. 18 launchers ka apna laser hai; laser on/off switch aur har level mein 3 hints
- Ice aur chain-lock bubbles: paas mein match karne se khulte hain
- Animation wali home screen. Events (missions, league, chests) Settings page mein hai. Reset Progress pehle poochhta hai aur wapas laya ja sakta hai
- 5 hearts, coins, gems, daily reward, missions, achievements, treasure chests, Lucky Spin, weekly leaderboard
- Leaderboard ke rivals computer players hain. Store sirf game ke coins aur gems se chalta hai, asli paisa nahi lagta.

## Android APK
Menu **Bubble Shooter > 2. Build Android APK**. File `Build/BubbleShooter3D.apk` mein banegi.
Play Store par daalne se pehle Project Settings > Player mein company name aur package name badlo (abhi `com.example.bubbleshooter3d` hai).
Input ke liye Active Input Handling "Input Manager (Old)" rakhna zaroori hai. Menu **1. Apply mobile settings** yeh khud set karta hai, saath mein icon, splash picture aur phone ke liye halki graphics settings bhi.

## Files (Assets/Scripts)
- `Bootstrap.cs` - Play par game start karta hai
- `GameController.cs` - hex grid, shooting, match, boosters, camera
- `GameUI.cs` - touch input, drawing helpers, HUD, background
- `GamePages.cs` - saari pages: home, worlds, levels, store, missions, settings, profile, chest wagairah
- `GameHome.cs` - home screen ki animation aur button effects
- `GameSkins.cs` - bubble themes, launchers, lasers, hint, Skins page
- `GameMeta.cs` - hearts, coins, gems, daily reward, missions, achievements, chests, spin, leaderboard
- `GameEnv.cs` - dragon, sign, rings, bubble shadows; `GameChest.cs` - level jeetne wali chest; `GameFx.cs` - beam, stars, glow
- `Visuals.cs` - meshes aur materials; `Resources/Shaders` - bubble, laser aur home screen ka look
- `Art.cs`, `Paint.cs` - chhoti effect textures code se bante hain
- `Levels.cs` - levels, `Themes.cs` - 5 worlds ke rang, `Sfx.cs` - awaaz aur music, `Save.cs` - progress PlayerPrefs mein

`Resources/UI` mein screens ki pictures hain. Number, bar aur button ki jagah code mein 940 x 1672 design pixel ke hisaab se likhi hai (home screen: 864 x 1821).

## Free assets
- Sounds: "Interface Sounds" by Kenney (www.kenney.nl), CC0
- Font: Baloo 2, SIL Open Font License (`Resources/Fonts/Baloo2-OFL.txt`)
