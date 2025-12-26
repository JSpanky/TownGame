# Towns (prototype)

This is a minimal prototype for "Towns" — an isometric, base-building / troop-training game.

Features in this prototype:
- Isometric tile rendering using simple GDI+ drawing
- Place buildings (click "Build Hut" then click the map)
- Train troops (click "Train Soldier" — units spawn from the TownCenter)
- Placeholder rendering when no PNG assets are present

How to run (Windows / .NET 7):

```powershell
dotnet run --project TownGame.csproj
```

Assets:
Place your pre-rendered PNGs in the `Assets` folder with names matching building/troop types (e.g. `Hut.png`, `TownCenter.png`, `Soldier.png`). The engine will draw these if present.

Next steps suggestions:
- Replace placeholder art with 2D pre-rendered PNGs (multiple animation frames per troop)
- Add build queues, resource generation, and persistent save/load
- Swap GDI+ for a renderer (MonoGame / SDL2 / Unity) if you need better performance and animation support
This is my attempt of making a clash of clans like game. Most of the images will be either copied online or ai generated because I want to focus on features and coding vs style at first. Once everything is working I will hopefully clean it up. 