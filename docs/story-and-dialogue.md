# Story and dialogue

Current in-game script snapshot: 2026-11-02. Spoken lines below are transcribed from the runtime quest components, including alternate/repeat branches. This Markdown is documentation, not a dialogue data file loaded by Unity. Edit the quest source and update this document together. Earlier review wording is historical.

## Cast and presentation

| Speaker | Identity / role |
| --- | --- |
| Player | Selected male student (glasses) or female student (no glasses, high bun); the same lines apply to either |
| An | Ponytail, glasses, blue youth-volunteer shirt; initial park guide, then recycling guide |
| Bình | Square-faced boy beside the magical tree |
| Châu | Goggles-wearing mechanic at the crafting station; builds the autosorter |
| Littering man | Comic character rescued after the final boss; no spoken text in the comic frames |

Portraits face the camera and use happy or concerned/frown expressions. Their mouth cycles while letters appear, then closes. Player identity chooses the appropriate portrait. Dialogue pauses the world and advances through Reveal/Continue or Enter/E/Space. Expression `Frown` means concerned, not necessarily angry.

## Opening comic

Wordless cartoon illustration on white pages. Frames reveal sequentially one second apart. Next appears after a further second once the page's frames are visible. The full-page monster reveal uses separate man, monster and background layers. The comic plays on each New Game after character selection. Finish or press Esc to proceed to campus. You can also replay it from the title menu.

| Page | Frames / action |
| --- | --- |
| 1 | Two HCMUT students walk toward the bus stop and talk; a man spits while holding a drink cup; he throws the cup away. |
| 2 | Male student picks up the discarded cup; the man shouts at the students; he attempts to punch them. |
| 3 | Full-page scene: the man notices something behind him; a trash-bag monster appears and swallows him, without graphic violence. |
| 4 | Male student takes the female student's arm and they run; they reach/board the bus; the bus leaves. |

The comic leads to title/campaign flow. New campaign campus arrival brings the bus to the stop, disembarks the selected student and companion, then navigation points to An. The unselected companion stays in the park when the students first reach her.

## Quest 1 — An at the park

Finish this conversation to unlock Map 1 and point navigation to the bus. Inventory teaching belongs to Quest 2, not this introduction.


Source: [QuestOneHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestOneHome2D.cs).

### First conversation

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Player | Frown / concerned | What's going on out there? Why are trash monsters appearing everywhere? |
| 2 | An | Frown / concerned | People have been littering and polluting the environment. All that pollution is causing trash monsters to appear. |
| 3 | Player | Frown / concerned | But why aren't the government and the military taking action? |
| 4 | An | Frown / concerned | They are working to bring the situation under control, but trash monsters are still appearing in some areas. |
| 5 | Player | Frown / concerned | So, what should we do now? |
| 6 | An | Happy | We can start by not littering. In the spirit of HCMUT students, will you volunteer to help save the environment? |
| 7 | Player | Happy | I will! |
| 8 | An | Happy | Great! Let's take the bus to the first location and clean up the area. |


## Map 1 — first-visit teaching

Seed 1701. Normal objectives are suspended during guided actions. The first reserved trash/enemy slots become the guided item and 1 HP practice monster; remaining objectives resume afterward. Each action lesson waits for the taught action. Defeat before completion leaves the tutorial incomplete for a later attempt.

| Step | An's expression | Dialogue / runtime values |
| --- | --- | --- |
| Move | Happy | Let's start with movement. Use W, A, S and D to move around. |
| Pick up | Happy | See that piece of trash? Move close to it, then right-click it to pick it up with your grabber and put it in your trash bag. |
| Health/damage | Frown / concerned | HP is your health. Enemy attacks reduce it. You currently have **{current HP} / {maximum HP}** HP. Your attack damage is **{equipped weapon damage, or base + legacy bonus}**. Damage tells you how much health each hit removes from an enemy. |
| Attack | Frown / concerned | A trash monster is approaching! Left-click or press Space to attack. This practice monster has only 1 HP. Keep your distance when it warns you before biting. |
| Completion | Happy | Defeat every monster and collect all the trash, including the items monsters drop. Watch the remaining enemies and trash on your HUD. When both reach zero, press E to return to school. Your collected trash is kept even if you are defeated. |

Source: [MapOneTutorial2D.cs](../Assets/Game/Code/Runtime/Quests/MapOneTutorial2D.cs). Values in braces are substituted from current player state; they are not literal spoken braces.


## Quest 2 — recycling and inventory

After the first Map 1 return, including defeat, talk to An. She leads the player to recycling and stays there. The lesson explains bins, asks the player to open inventory away from interactions, then practices sorting. Alternate lines handle missing trash and repeat help.

Source: [QuestTwoHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestTwoHome2D.cs).

### First Return

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Facing trash monsters for the first time is tough, isn't it? That's why we shouldn't litter—it only creates more of them. |
| 2 | Player | Frown / concerned | The monsters are really strong. How can I defeat them? |
| 3 | An | Happy | I'll help you get stronger. Follow me! |

### Explain Bins

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | This is the recycling station. Let's sort the trash you collected. |
| 2 | An | Happy | Drag each piece of trash out of your bag and drop it into the matching open bin. |
| 3 | An | Happy | Your bag shows up to five pieces at a time. When you sort one, another appears if you still have trash left. |
| 4 | An | Happy | The grey bin is for other waste. Each piece you put in it earns recycling points. You'll use those points to learn recipes later. |
| 5 | An | Happy | The blue bin is for recyclable waste. When its bar fills up, you'll receive either aluminum foil or recycled plastic. |
| 6 | An | Happy | The green bin is for organic and food waste. Fill its bar to receive fertilizer. |
| 7 | An | Happy | The yellow bin is for hazardous waste. When its bar fills up, you'll receive either a battery or a gear. |
| 8 | An | Happy | Keep the materials you earn. Later, you'll use them to craft weapons, armor and useful equipment. To check them, close the recycling menu, step away from the station, and press E to open your inventory. Look in your Backpack to see your materials. You can only open your inventory here at school. |

### Begin Practice

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Your bag is empty for now. Bring some trash back after your next run and try sorting it here. |
| 2 | An | Happy | Give it a try—sort a piece of trash into the correct bin. |

### Finish Lesson

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Got it? Great! Let's take the bus again and try cleaning up more of the area. Let's go! |


## Quest 3 — meet the specialists

After the second Map 1 return and Quest 2 completion, An leads the player to Bình, then Châu. Their introductions unlock the parallel tree/crafting lessons. An returns to recycling alone; the player stays beside Châu.

Source: [QuestThreeHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestThreeHome2D.cs).

### Return Conversation

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Player | Frown / concerned | The monsters are still too hard to defeat. |
| 2 | An | Frown / concerned | Sorry! I forgot to explain how to upgrade your weapons. Let me introduce you to someone who can help. Follow me! |

### Introduce Bình

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Hi, Bình! This is our new volunteer. They're helping us clean up the polluted areas. |
| 2 | Bình | Happy | Great! Nice to meet you. I look after our school's magical tree. It's been affected by the pollution too. When you have time, come back and help me clean it up. |
| 3 | An | Happy | You can visit Bình later to lend a hand. He has some great advice about restoring the environment—trust me! |
| 4 | An | Happy | Now, let's meet someone who can help you upgrade your gear. |

### Introduce Châu

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Hi, Châu! Meet our new volunteer. They're helping us clean up the polluted areas. |
| 2 | Châu | Happy | Hey! Nice to meet you. I'm up to my goggles in engineering projects. Come back when you have time—I could use a hand building things! |
| 3 | An | Frown / concerned | Wait… did you take the Faculty of Mechanical Engineering's machine and bring it here? |
| 4 | Châu | Happy | Haha! Anything for science! |
| 5 | An | Happy | Come back later and give Châu a hand. She knows a lot about engineering—and turning recycled materials into useful gear. Trust me! |
| 6 | An | Happy | If you need anything else, you can find me at the recycling station. See you around! |


## Quest 4 — restore and fertilize the tree

Opening includes alternate instructions for an already-clean tree; these are branches, not two consecutive lines. Hold E for three seconds to clean, talk to Bình about fertilizer, right-click nearby to fertilize, then return for the apple explanation.

Source: [QuestFourHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestFourHome2D.cs).

### Opening

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Bình | Frown / concerned | Hi! You're our new volunteer, right? I'm having trouble with the magical tree. The pollution has made it sick. Could you help me restore it? |
| 2 | Player | Happy | Of course! What can I do to help? |
| 3 | Bình | Happy | You've already cleaned away the pollution—thank you! Let's help the tree grow golden apples. |
| 4 | Bình | Frown / concerned | First, we need to clean away the pollution. Stand close to the tree and hold E for three seconds. You only need to clean it once. |

### Explain Fertilizer

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Bình | Happy | Look at those golden leaves! The tree is healthy again. Now we can help it grow golden apples. |
| 2 | Bình | Happy | You'll need fertilizer. You can get it by sorting organic and food waste into the green bin at the recycling station. |
| 3 | Bình | Happy | Once you have some fertilizer in your bag, stand close to the clean tree and right-click. You don't need to open your inventory to use it. |
| 4 | Bình | Happy | Each application uses one fertilizer and adds an apple directly to your Backpack. At first, the tree gives golden apples. |
| 5 | Bình | Happy | After ten applications, it becomes a diamond tree! The blue bar beneath it shows your progress. Your tenth application gives the first diamond apple, and every application after that gives another. |

### Closing

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Bình | Happy | To eat an apple, step away from the tree and anyone you can talk to, then press E to open your inventory. You'll find your apples in your Backpack. |
| 2 | Bình | Happy | Eating a golden apple permanently increases your maximum health by one point. It helps you become tougher for future cleanup runs, but it doesn't refill your current health. |
| 3 | Bình | Happy | Once the tree upgrades, eat its diamond apples the same way. Each one permanently adds five maximum health points, without refilling your current health. |
| 4 | Player | Happy | So the waste we recycle can help the tree—and help us get stronger too! |
| 5 | Bình | Happy | Exactly! Thank you so much for helping me restore the tree. Keep fertilizing it to unlock diamond apples! |
| 6 | Player | Happy | You're welcome, Bình! I'm glad I could help. |


## Quest 5 — learn crafting

Talk to Châu, open the workbench, read her explanation, forge equipment and return to her. The workbench is read-only during its explanation. If materials are missing, the objective points to recycling.

Source: [QuestFiveHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestFiveHome2D.cs).

### Opening

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Châu | Frown / concerned | Hi there! You're our new volunteer, right? I've got a mountain of crafting projects to finish. Could you give me a hand? |
| 2 | Player | Happy | Sure! How can I help? |
| 3 | Châu | Happy | Let's turn some recycled materials into equipment! Walk up to the crafting station and press E to open the workbench. |

### Explain Workbench

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Châu | Happy | Start by selecting a recipe on the left. The plastic tube recipe is already yours—you don't need to spend any recycling points to learn it. |
| 2 | Châu | Happy | For other equipment, use recycling points to learn its recipe. Once you've learned a recipe, you keep it. You'll still need its materials each time you craft an item. |
| 3 | Châu | Happy | Below the recipe list, you'll see the item's picture, the materials it needs, and its damage or armor points. Each number comes before its material icon. |
| 4 | Châu | Happy | A plastic tube needs one recycled plastic and one aluminum foil. If you're short on materials, sort more trash at the recycling station and come back. |
| 5 | Châu | Happy | Drag the materials from the bag below onto the table, one piece at a time. Another piece of the same material will appear if you still have some left. Add the amounts shown in the recipe. |
| 6 | Châu | Happy | When all the materials are on the table, move your mouse over it. Your cursor becomes a hammer! Click repeatedly to raise the forging bar. |
| 7 | Châu | Happy | Keep hammering—the bar drops between hits. Push it all the way up to green to finish your equipment. |
| 8 | Châu | Happy | Don't worry if the bar falls. You won't lose materials just for slowing down. They are only used when you finish crafting the item. |

### Closing

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Châu | Happy | Nice work! Your new equipment is in your Backpack. Close the workbench, step away from stations and anyone you can talk to, then press E to open your inventory. |
| 2 | Châu | Happy | Click your weapon, then click the weapon slot to equip it. Armor goes into the armor slot the same way. |
| 3 | Châu | Happy | Weapons help you defeat monsters. The plastic tube deals two damage per hit. You can craft stronger weapons later, and the air gun lets you attack from a distance. |
| 4 | Châu | Happy | Armor protects you from attacks. Each armor point blocks one enemy attack, whatever its damage, and gives you one second of protection to get away. |
| 5 | Châu | Happy | Used armor points won't return during a run. They refill when the run ends, even if you're defeated. Better armor gives you more points, and energy armor also reflects the damage of a blocked attack. |
| 6 | Player | Happy | So sorting trash gives us the materials to make better equipment. That should make the next cleanup easier! |
| 7 | Châu | Happy | Exactly! Thanks for helping me craft some equipment. Come back whenever you're ready to make something new! |
| 8 | Player | Happy | You're welcome, Châu! Thanks for showing me how it works. |


## Quest 6 — build the autosorter

Available after the specialist introductions, crafting lesson and a successful Map 1 clear. Hand in 2 plastic, 2 foil, 1 battery and 1 gear; no point unlock. The insufficient-material line is a repeat branch. Châu walks to the platform, kneels/hammers for construction, explains the machine, then returns to the forge.

Source: [QuestSixHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestSixHome2D.cs).

### Opening

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Player | Frown / concerned | You look like something's bothering you. What's wrong? |
| 2 | Châu | Frown / concerned | I need to build a trash-sorting machine for my assignment, but I don't have enough materials to finish it. |
| 3 | Player | Happy | Don't worry. Let me help you gather what you need! |
| 4 | Châu | Happy | Thank you! Bring me two recycled plastic, two aluminum foil, one battery and one gear. No recycling points are needed. |

### Hand In

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Châu | Happy | I still need two recycled plastic, two aluminum foil, one battery and one gear. You can get them by sorting trash at the recycling station. |

### Explain Machine

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | Châu | Happy | Thank you so much! Now I can write my report and show the machine to my lecturer. |
| 2 | Châu | Happy | To use it, open the recycling station menu and press Auto Sort. Each press sorts up to five displayed items. |
| 3 | Châu | Happy | If you still have trash left, the next batch appears. Press Auto Sort again to sort those items too. Give it a try and tell me what you think! |
| 4 | Player | Happy | Wow, that's impressive! I'll try it out and let you know how it goes. |


## Quest 7 — successfully clear Map 2

Navigation-only quest: no new spoken conversation. After Quest 6 completion, point to the bus and clear Map 2 successfully. Travel itself unlocks earlier, when Quest 6 becomes available.


## Quest 8 — final boss briefing

After Map 2 success, talk to An at recycling. Completing the conversation saves boss access and points navigation to the bus. Defeat alone does not complete Map 2.

Source: [QuestEightHome2D.cs](../Assets/Game/Code/Runtime/Quests/QuestEightHome2D.cs).

### Boss briefing

| # | Speaker | Expression | Dialogue |
| --- | --- | --- | --- |
| 1 | An | Happy | Wow, impressive! You've cleaned up almost all the polluted areas. |
| 2 | An | Frown / concerned | But there's still one threat left—a powerful trash monster. Make sure you're well prepared before you face it. |
| 3 | Player | Happy | Don't worry. I'll get ready and face it to protect our environment! |
| 4 | An | Happy | Thank you so much! Break a leg out there! |


## Ending comic

After boss victory and E, use the same white-page/sequential-reveal mechanism as the opening. Illustration remains cartoon and non-graphic. The existing comic artwork depicts the established students; dialogue identity selection does not dynamically repaint comic panels.

| Page | Frames / action |
| --- | --- |
| 1 | Monster spits out the swallowed man; the student helps him and he promises not to litter through a no-littering symbol bubble; student boards the bus and waves goodbye. |
| 2 | Return outside the campus gate; inside campus the student raises a hand and friends celebrate. |
| 3 | Thank-you page reminding players not to litter and to recycle; finish returns to campus. |

No invented comic speech is added here. Sources: [OpeningComicUI](../Assets/Game/Code/Runtime/Presentation/OpeningComicUI.cs), [EndingComicUI](../Assets/Game/Code/Runtime/Presentation/EndingComicUI.cs).

## Maintaining the script

The tables preserve the implemented wording, including short repeat/alternate branches. Section headings identify conversation blocks, not extra dialogue shown to players. Change the relevant `Quest*Home2D` component or `MapOneTutorial2D`, its expression flag and action callbacks together; then refresh this snapshot. Do not restore a historical approved draft over later implemented tree/recipe/quest updates without checking the current rules.
