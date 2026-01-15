Build instructions — MateEngine remote plugin DLL
===============================================

What this produces
- A compiled DLL: bin/Release/net48/MateEngineRemotePlugin.dll
  (contains the ExternalControlServer, RemoteAvatarAdapter, MainThreadDispatcher types compiled into a single plugin assembly)

Prerequisites (local build)
- Windows recommended for net48 builds.
- Visual Studio (Community/Professional) with .NET desktop development / MSBuild, or MSBuild/VS Build Tools installed.
- .NET Framework Developer Pack 4.8 installed.
- Alternatively, .NET SDK + Visual Studio/MSBuild present; dotnet build supports SDK-style projects targeting net48 if the dev pack is installed.

Required files you must provide
- websocket-sharp.dll (Unity-compatible build). Place it at: libs/websocket-sharp.dll
  - This repo references it via a HintPath in Plugin.csproj.
  - You can get websocket-sharp from the project repo and build it, or download a prebuilt build that matches Unity's runtime. I recommend a mono/.NET4.x compatible build.

Build on your machine (Visual Studio)
1. Open Plugin.csproj in Visual Studio (File → Open → Project/Solution).
2. Ensure libs/websocket-sharp.dll exists in the repo path.
3. Restore NuGet packages (Newtonsoft.Json).
4. Build → Configuration = Release → Build Solution.
5. Find DLL in: bin\Release\net48\MateEngineRemotePlugin.dll

Build from command-line (Windows PowerShell)
1. Ensure dotnet CLI and .NET Framework developer pack present.
2. From repo root:
   dotnet restore Plugin.csproj
   dotnet build Plugin.csproj -c Release

CI / GitHub Actions
- The .github/workflows/build.yml workflow will:
  - verify libs/websocket-sharp.dll exists,
  - restore NuGet (Newtonsoft.Json),
  - build the project,
  - upload MateEngineRemotePlugin.dll as a workflow artifact.
- Trigger by pushing to main or run workflow_dispatch.

After build — installing into Mate-Engine
1. Copy the compiled DLL:
   - bin/Release/net48/MateEngineRemotePlugin.dll
   to your Mate-Engine project under:
   - <Mate-Engine repo root>/Assets/Plugins/MateEngineRemotePlugin.dll

2. Ensure dependencies are present in Mate-Engine/Assets/Plugins:
   - Newtonsoft.Json.dll
   - websocket-sharp.dll

   If the DLLs are not present, copy them into the same folder (Assets/Plugins/).

3. In Unity Editor:
   - Create a new empty GameObject named "RemoteApiBootstrap".
   - Attach MainThreadDispatcher and ExternalControlServer (the types are located in the plugin DLL).
   - Configure port and apiToken in the inspector and run the Editor.

Notes & troubleshooting
- If Unity throws compatibility issues for the DLL:
  - Verify the TargetFramework (we used net48) matches the Unity runtime settings (scripting runtime compatibility: .NET 4.x Equivalent).
- If you prefer to compile a .NET Standard 2.0 DLL instead (netstandard2.0), you can change Plugin.csproj to <TargetFramework>netstandard2.0</TargetFramework>. However websocket-sharp may not be netstandard-compatible — in that case you must choose a websocket library available for netstandard or include the proper websocket-sharp port.
- If the GitHub Action fails because websocket-sharp is missing: upload the DLL into libs/ in the repo or modify the workflow to fetch a supported websocket-sharp binary from a trusted URL.

If you want, I can:
- Provide an alternative csproj targeting netstandard2.0 and show changes required if you want to use a netstandard-compatible WS library.
- Produce a full GitHub Action that will also fetch a known websocket-sharp build from an URL (I will need the exact URL or permission to choose a public release).
- Help you pick/build a websocket-sharp DLL compatible with Unity / IL2CPP (for Editor/Standalone, use Mono/Net4.x builds).
