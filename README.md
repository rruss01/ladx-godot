# ladx-godot

My best attempt at recreating one of my favorite games ever using Godot .NET.

## About

Godot seemed extremely daunting to me as a beginner, so I figured I'd try to learn it by building *Link's Awakening DX* as accurately as possible (minus, of course, the insertion of my own character). This has, so far, been extremely successful, so I'm currently deciding how much of the game I want to re-create before considering the project finished. At a bare minimum, I want the entire game to be playable, meaning:

- All dungeons (including Color Dungeon and Wind Fish's Egg) complete
- Saving/Loading + progress flags
- All items, including trading quest items and secret seashells, are obtainable

Things like the fishing minigame, cutscenes (outside of the easier ones), and photos wouldn't be required, but if I keep making progress at this pace, I may as well complete everything.

## Tools

There are a couple Python tools in here to make my life a little easier. Specifically, `build_tile_ids.py` takes a PNG file of a map, creates an atlas of unique tiles ordered by usage, assigns IDs, and creates files that link them to the engine. Interactive tiles, animated tiles, and terrain info reference these values. Changing them can be a massive pain, but it's often necessary as the map files found on Spriters Resource aren't always 100% accurate, and sometimes tiles need to be added because they don't show up until a certain event takes place (i.e., the "dug" tile created by the shovel).

## Future Plans

The whole point of doing this project is to learn Godot and learn the ins and outs of the Link's Awakening engine. I love the way the GBC Zelda games feel, and with *Mina the Hollower* winning Indie Game of the Year in 2026, I know I'm not alone. I'd love to expand the items in this game to include items found in other Zelda games, write some of my own music, and attempt to build my own dungeons. So far, though, the only goal is finishing the game. 

## Acknowledgments

- Most of the assets (tilesets, NPCs, enemies) were ripped by [Mister Mike](https://www.spriters-resource.com/profile/mistermike/).
- The player sprites that weren't drawn by me were heavily adapted from [Linker](https://twitter.com/BenjaminMaksym)'s Richard sprite set on [LADXR](https://github.com/daid/LADXR). 
- Any effects not found on Spriters Resource were drawn by me. 
- Nearly all of the values used in this project come directly from [the game's disassembly](https://github.com/zladx/LADX-Disassembly).

