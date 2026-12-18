CHICKEN DEFENSE - audio pack (45 SFX + 2 music tracks)
Copy the "Audio" folder into Assets/ of the Unity project (Assets/Audio/SFX, Assets/Audio/Music).
SFX: 44.1 kHz mono WAV, synthesized (8-bit chiptune style), no licence restrictions.
Music: OGG Vorbis converted from your mp3 loops (smaller, and loops without a gap in Unity).

Unity import tips
- SFX: Load Type = Decompress On Load, Compression = PCM or ADPCM, Force To Mono.
- Music: Load Type = Streaming, Compression = Vorbis. Turn Loop on in the AudioSource.

NAME                         WHERE TO PLAY IT (script)
ui_click                     any button press (ButtonFx.cs)
ui_back                      back / close in menu and settings (MenuUI.cs)
ui_error                     not enough coins / eggs, order failed to send (ShopUI.cs, OrderUI.cs)
ui_buy                       successful purchase (ShopUI.cs)
ui_spend                     coins spent (SpendFx.cs)
ui_swipe                     shop page swipe (ShopUI.cs)
ui_open_backpack             backpack opens (BackpackUI.cs)
ui_close_backpack            backpack closes (BackpackUI.cs)
farm_plant                   seed planted (Plot.cs / PlotSlot.cs)
farm_water                   plot watered (Plot.cs)
farm_well_fill               water filling at the well (Well.cs)
farm_harvest                 crop harvested (Plot.cs)
farm_pickup                  pick up an item / egg / wheat (WheatDrop.cs, Egg.cs)
farm_coin                    coin earned (Inventory.cs)
farm_sell                    order paid / crops sold (TruckManager.cs)
farm_pills                   pills applied to a plot (Plot.cs)
chicken_cluck1/2/3           random chicken cluck (Chicken.cs), vary pitch 0.9-1.1
chicken_egg                  egg laid (Chicken.cs, Egg.cs)
shot_wood                    wooden turret shot (Turret.cs)
shot_crossbow                crossbow turret shot (Turret.cs)
shot_machinegun              machine gun, played on every shot (Turret.cs), keep volume ~0.5
hit_enemy                    projectile hits an enemy (Projectile.cs)
enemy_die                    animal dies (Enemy.cs)
enemy_fox / wolf / bear      spawn / attack sound per animal type (Enemy.cs)
fence_hit                    animal bites the fence (Fence.cs)
fence_break                  fence section destroyed (Fence.cs)
trap_snap                    trap triggers (Trap.cs)
trap_set                     trap placed (TrapSpots.cs)
bug_bite                     bug bites a crop (Bug.cs)
bug_die                      bug dies (Bug.cs)
player_hurt                  player takes damage (PlayerController.cs / DamageHeart.cs)
doll_pop                     doll / scarecrow used (Doll.cs)
wave_start                   "WAVE N IS COMING!" (WaveBanner.cs)
airdrop_fall                 airdrop starts falling (Airdrop.cs)
airdrop_land                 airdrop lands (Airdrop.cs)
truck_arrive                 truck arrives (TruckManager.cs / TruckFleet.cs)
truck_leave                  truck leaves (TruckManager.cs)
order_ok                     order sent successfully (OrderUI.cs)
order_fail                   order failed (OrderUI.cs)
step1 / step2                player footsteps, alternate (PlayerController.cs)

MUSIC
music_morning_in_the_garden  menu + calm gameplay
music_seeds_and_sunshine     gameplay (or alternate with the first track)
