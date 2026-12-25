"""Every third-party asset the game uses. All are CC0. Left: game name, right: source id."""
# Tileable block materials from Poly Haven, 1K.
PH_TEX = dict(
 grass='leafy_grass', dirt='dirt', stone='rock_face_03', deepslate='dark_rock', cobblestone='rustic_stone_wall', gravel='gravel_floor_02',
 sand='sand_01', red_sand='red_sand', snow='snow_02', clay='clay_floor_001', mud='brown_mud', moss='rock_pitted_mossy', forest_floor='forrest_ground_01',
 podzol='forest_leaves_02', marble='marble_01', granite='granite_tile', sandstone='sandstone_cracks', sandstone_blocks='large_sandstone_blocks',
 basalt='dark_rock_02', lichen_rock='lichen_rock', mossy_cobble='mossy_cobblestone', autumn_floor='leaves_forest_ground', dry_ground='mud_cracked_dry_03', farmland='farm_soil',
 bark_oak='bark_brown_02', bark_pine='pine_bark', bark_birch='bark_platanus', bark_willow='bark_willow', bark_palm='palm_tree_bark', bark_cherry='sakura_bark',
 planks_oak='oak_wood_planks', planks_walnut='dark_wooden_planks', planks_pine='brown_planks_05', planks_white='white_planks_clean', planks_cedar='japanese_cedar_planks',
 planks_weathered='weathered_planks', planks_deck='wood_floor_deck', parquet_herringbone='herringbone_parquet', parquet_diagonal='diagonal_parquet', laminate='laminate_floor_02',
 plywood='plywood', siding='weathered_plank_siding', panel_wood='wooden_panels', veneer_walnut='black_walnut_veneer_01', veneer_oak='oak_veneer_01', bamboo='bamboo_wall',
 brick_red='red_brick', brick_white='white_bricks', brick_yellow='yellow_bricks', brick_dark='dark_brick_wall', brick_mossy='mossy_brick', brick_castle='castle_brick_02_red',
 stone_bricks='stone_brick_wall_001', stone_medieval='medieval_blocks_02', cinder_block='concrete_block_wall', sandstone_bricks='white_sandstone_bricks', stacked_stone='stacked_stone_wall',
 concrete='smooth_concrete_floor', concrete_raw='concrete_wall_001', concrete_panels='concrete_panels', plaster='white_plaster_02', stucco='white_stucco', clay_plaster='clay_plaster',
 tile_marble='marble_tiles', tile_metro='long_white_tiles', tile_floor='floor_tiles_06', tile_interior='interior_tiles', tile_blue='blue_floor_tiles_01', terrazzo='terrazzo_tiles',
 slate_floor='slate_floor', tile_checker='checkered_pavement_tiles', tile_terracotta='terracotta_floor_tiles', tile_mosaic='marble_mosaic_tiles', tile_square='square_tiles',
 roof_clay='clay_roof_tiles_02', roof_grey='grey_roof_tiles_02', roof_slate='roof_slates_02', roof_red='red_slate_roof_tiles_01', thatch='thatch_roof_angled',
 metal_plate='metal_plate', corrugated='corrugated_iron_02', rusty_metal='rusty_metal_02', metal_blue='blue_metal_plate', metal_green='green_metal_rust',
 asphalt='asphalt_02', cobble_road='cobblestone_floor_04', pavement_herringbone='herringbone_pavement', stone_path='grey_stone_path', pavers='concrete_pavers', gravel_road='gravel_road',
 wool='wool_boucle', leather='brown_leather', velvet='velour_velvet', carpet='dirty_carpet', hessian='hessian_230', tatami='tatami_mat', bookcloth='book_pattern',
)
# ambientCG, 1K JPG packages.
ACG = ['LeafSet005','LeafSet010','LeafSet016','LeafSet021','LeafSet024','LeafSet027','LeafSet029','LeafSet019','PineNeedles001','Foliage001','Foliage003','Foliage005','Foliage007','Foliage008',
 'TreeEnd001','TreeEnd002','TreeEnd004','Ice002','Ice003','Metal034','Metal032','Lava004','Grass004','Grass005','Snow006','Rock035','Bark001','Bark007']
# Furniture and props placed as real models, Poly Haven glTF with 1K textures.
PH_FURN = '''ArmChair_01 Sofa_01 sofa_02 sofa_03 painted_wooden_sofa mid_century_lounge_chair modern_arm_chair_01 GreenChair_01 Rockingchair_01 Ottoman_01 chinese_armchair chinese_sofa
WoodenChair_01 SchoolChair_01 dining_chair_02 painted_wooden_chair_01 plastic_monobloc_chair_01 bar_chair_round_01 metal_stool_01 wooden_stool_01 folding_wooden_stool painted_wooden_bench
dining_table WoodenTable_01 WoodenTable_02 WoodenTable_03 round_wooden_table_01 CoffeeTable_01 modern_coffee_table_01 modern_coffee_table_02 gothic_coffee_table coffee_table_round_01 side_table_01 side_table_tall_01 chinese_tea_table
SchoolDesk_01 metal_office_desk ClassicConsole_01 chinese_console_table outdoor_table_chair_set_01 wooden_picnic_table
GothicBed_01 vintage_day_bed old_bed_frame ClassicNightstand_01 painted_wooden_nightstand
GothicCabinet_01 GothicCommode_01 modern_wooden_cabinet painted_wooden_cabinet chinese_cabinet drawer_cabinet vintage_wooden_drawer_01 wooden_bookshelf_worn Shelf_01 painted_wooden_shelves wooden_display_shelves_01 steel_frame_shelves_01 worn_metal_rack
electric_stove vintage_microwave vintage_electric_kettle barrel_stove scandinavian_masonry_heater Television_01 television_02 boombox classic_laptop gaming_console vintage_telephone_wall_clock CashRegister_01
Chandelier_02 lantern_chandelier_01 chinese_chandelier modern_ceiling_lamp_01 hanging_industrial_lamp industrial_wall_lamp industrial_wall_sconce desk_lamp_arm_01 Lantern_01 wooden_lantern_01 vintage_oil_lamp street_lamp_01 street_lamp_02 caged_hanging_light ceiling_fan
vintage_grandfather_clock_01 mantel_clock_01 wall_clock ornate_mirror_01 fancy_picture_frame_01 hanging_picture_frame_01 hanging_picture_frame_02 standing_picture_frame_01 chinese_screen_panels standing_chalkboard_01 dartboard
potted_plant_04 calathea_orbifolia_01 anthurium_botany_01 planter_box_01 planter_box_02 antique_ceramic_vase_01 ceramic_vase_01 ceramic_vase_03 brass_vase_02 marble_bust_01 horse_statue_01 gothic_statue concrete_cat_statue garden_gnome chess_set Ukulele_01 throw_pillows_01
Barrel_01 wine_barrel_01 wooden_crate_01 wooden_crate_02 wooden_bucket_01 cardboard_box_01 wicker_basket_01 metal_trash_can treasure_chest stone_fire_pit modular_street_seating wooden_ladder brass_pot_01 pot_enamel_01 wooden_bowl_01 food_apple_01'''.split()
# Plants photographed by the asset builder into leaf and flower cards.
PH_PLANT = '''fern_02 nettle_plant weed_plant_02 shrub_sorrel_01 shrub_02 shrub_03 shrub_04 flower_empodium flower_gazania flower_heliophila flower_stinkkruid flower_ursinia dandelion_01 periwinkle_plant crystalline_iceplant
 grass_bermuda_01 fir_sapling cheiridopsis_succulent'''.split()
