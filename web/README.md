# Shelter in the browser

three.js draws the game; the C# simulation in `sim/Shelter.Logic` runs it, compiled to WebAssembly.

    npm install
    npm run sim      # compile the simulation into public/sim (needs the .NET 8 SDK)
    npm run dev      # play at the printed address; use the Network one on a phone on the same Wi-Fi
    npm run build    # static site in dist/

Models: `Blender -b --factory-startup -P art/blender/export_web.py -- $PWD/web/public/models`

- `sim/Shelter.Web/Bridge.cs` is the only door between the two. It holds no rules.
- `src/data` talks to the rules and keeps the save. `src/content` holds names, texts and icons.
- `src/viewmodel` works out what each screen says; it never touches the page. `src/view` draws it.
- `src/app` runs the clock and turns taps into commands. `src/scene` is everything in 3D.
- How the game plays: `docs/playbook/`.
