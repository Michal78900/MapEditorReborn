# Note: This is WIP project of MapEditorReborn for LabAPI. Join discord for more info.

[![MapEditorReborn](https://i.imgur.com/CeemJnt.png)](https://discord.gg/JwAfeSd79u)

<h1 align="center">MapEditorReborn (LabAPI edition)</h1>
<h3 align="center"><a href="https://store.steampowered.com/app/700330/SCP_Secret_Laboratory/">SCP: Secret Laboratory</a> plugin allowing to spawn and modify various objects.</h3>
<div align="center">
    
<img src="https://img.shields.io/github/downloads/Michal78900/MapEditorReborn/total?style=for-the-badge&logo=github" alt="Downloads">
<a href="https://discord.gg/JwAfeSd79u">
    <img src="https://img.shields.io/discord/947849283514814486?style=for-the-badge&logo=discord" alt="Chat on Discord">
</a>    

</div>

# Installation
Put your [`MER.dll`](https://github.com/Michal78900/ProjectMER/releases/latest) file in `LabAPI/plugins/global/`.

Unzip [`Harmony-Fat.2.3.6.0.zip`](https://github.com/pardeike/Harmony/releases/download/v2.3.6.0/Harmony-Fat.2.3.6.0.zip).

Within the unzipped archive, move `net48/0Harmony.dll` to `LabAPI/dependencies/global/`.

Once your plugin loads, it will create a directory at `LabAPI/configs/MER`. This directory will contain two sub-directories: **Schematics** and **Maps**.

> **Upgrading from ProjectMER:** the plugin was renamed to `MER`. Move the contents of `LabAPI/configs/ProjectMER/` (`Maps`, `Schematics`) to `LabAPI/configs/MER/`, and move the plugin's `config.yml` from the `ProjectMER` config folder to the `MER` one. Delete the old `ProjectMER.dll`.

**[Wiki (WIP)](https://github.com/Michal78900/ProjectMER/wiki)**

**[Full MER tutorial](https://docs.google.com/document/d/10V2PnqobeBFb2xTFIHSGmM2KK9_h2wethiVQdcjyhGc/edit?usp=sharing)**

**More support can be found on a [Discord](https://discord.gg/JwAfeSd79u) server**

# Credits
- Plugin made by [Michal78900](https://github.com/Michal78900)
- Original plugin idea and code overhaul by [Killers0992](https://github.com/Killers0992)
- Another code overhaul and documentation by [Nao](https://github.com/NaoUnderscore)
- Testing the plugin by Cegła, The Jukers server staff and others
