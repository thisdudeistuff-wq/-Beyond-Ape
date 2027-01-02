"""Download the CC0 Poly Haven source assets used by the art pipeline into a cache directory.

usage: fetch_polyhaven.py CACHE_DIR
"""
import concurrent.futures as cf, json, os, sys, urllib.request

CACHE = sys.argv[1]
TEX = """decrepit_wallpaper dirty_carpet ceiling_interior beige_wall_001 yellow_plaster worn_plaster_wall old_linoleum_flooring_01
concrete_wall_008 concrete_wall_006 concrete_floor_worn_001 damaged_concrete_floor_02 rusty_metal_02 rusty_metal_04 metal_grate_rusty painted_brick green_metal_rust blue_metal_plate metal_plate rust_coarse_01 rusty_painted_metal
square_tiled_wall long_white_tiles interior_tiles blue_floor_tiles_01 marble_mosaic_tiles square_tiles_03 white_plaster_02 rounded_square_tiled_wall
terrazzo_tiles herringbone_parquet wood_cabinet_worn_long plastered_wall_04 concrete_panels fabric_leather_02 velour_velvet marble_01 brushed_concrete synthetic_wood curly_teddy_natural brown_leather leather_white denim_fabric knitted_fleece tree_bark_03 bark_brown_02 forest_floor
forrest_ground_01 brown_mud_leaves_01 cobblestone_floor_08 asphalt_02 rock_face_03 gravel_ground_01 playground_sand corrugated_iron grey_roof_tiles rock_wall_08 rocks_ground_04 rock_wall_10 old_stone_wall_02 castle_wall_slates pine_bark
dark_wooden_planks old_wooden_floor_02 dark_paneled_wood peeling_painted_wall""".split()
MODELS = """SchoolChair_01 metal_office_desk ArmChair_01 wall_clock Television_01 cardboard_box_01 mounted_fluorescent_lights security_camera_01 fire_alarm korean_fire_extinguisher_01 WetFloorSign_01 drawer_cabinet potted_plant_02 trashbag power_box_01 wheelchair_01 hanging_picture_frame_01 metal_trash_can
Barrel_01 barrel_03 utility_box_01 utility_box_02 steel_frame_shelves_01 steel_frame_shelves_03 metal_tool_chest worn_metal_rack industrial_caged_sconce caged_hanging_light hand_truck old_military_compressor portable_generator propane_tank ladder_sectioned_01 wooden_crate_01 wooden_crate_02 plastic_crate_01 industrial_wall_lamp metal_jerrycan old_tyre korean_public_payphone_01
rubber_duck_toy lifebuoy plastic_monobloc_chair_01 marble_bust_01 potted_plant_04 life_jacket
CoffeeCart_01 CashRegister_01 Sofa_01 sofa_02 coffee_table_round_01 pachira_aquatica_01 calathea_orbifolia_01 potted_plant_01 ClassicConsole_01 boombox standing_chalkboard_01 Chandelier_03 Lantern_01 wooden_display_shelves_01 dartboard modern_ceiling_lamp_01 vintage_suitcase garden_gnome bananas concrete_cat_statue Shelf_01 mid_century_lounge_chair hanging_industrial_lamp planter_box_01 modular_street_seating vintage_grandfather_clock_01 fern_02
fishermans_hat old_gas_mask round_spectacles vintage_flashlight portable_cassette_player crowbar_01 binoculars Megaphone_01 vintage_oil_lamp circuit_board
Ottoman_01 bar_chair_round_01 wooden_bookshelf_worn fancy_picture_frame_01 fancy_picture_frame_02 painted_wooden_bench chinese_screen_panels vintage_cabinet_01 brass_vase_01 tool_cart industrial_storage_cart portable_welding_cart drill_press_01 old_bed_frame wicker_basket_01 medical_box
shrub_03 shrub_sorrel_01 weed_plant_02 rock_moss_set_01 namaqualand_boulder_04 tree_stump_01 street_lamp_01 street_lamp_02 wooden_picnic_table large_iron_gate root_cluster_01 dead_tree_trunk planter_box_02 watering_can_metal_01 outdoor_table_chair_set_01 rock_07 rock_09 rock_face_01 rock_face_02 dry_branches_medium_01 concrete_road_barrier_02 covered_car stone_fire_pit wooden_stool_01 dead_quiver_trunk
chess_set picke_dirty_01 sledgehammer_01 wooden_lantern_01 barrel_stove wooden_barrels_01 wine_barrel_01 wooden_ladder_02 overhead_crane metal_toolbox old_military_crate treasure_chest wooden_table_02 round_wooden_table_01 GothicCabinet_01 sofa_03 modern_arm_chair_01 modern_coffee_table_01 side_table_01 industrial_pipe_lamp television_02 projector_screen industrial_microscope vintage_microscope rubber_boots wooden_bucket_01 street_rat horse_statue_01 lion_head gothic_statue ornate_mirror_01 throw_pillows_01 book_encyclopedia_set_01 flood_lights portable_searchlight modular_wooden_pier old_drill_press spinning_wheel_01
Rockingchair_01 GothicBed_01 GothicCommode_01 dining_table dining_chair_02 brass_candleholders wooden_candlestick mantel_clock_01 painted_wooden_cabinet electric_stove wooden_axe handsaw_wood gothic_statue WoodenTable_01 ClassicNightstand_01 Chandelier_01 antique_ceramic_vase_01 vintage_day_bed standing_picture_frame_01""".split()

def get(url, path=None):
    if path and os.path.exists(path): return
    req = urllib.request.Request(url, headers={'User-Agent': 'cc0-asset-pipeline'})
    for k in range(4):
        try:
            data = urllib.request.urlopen(req, timeout=60).read(); break
        except Exception:
            if k == 3: raise
    if path is None: return json.loads(data)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path + '.part', 'wb') as f: f.write(data)
    os.replace(path + '.part', path)

def tex(t):
    f = get(f'https://api.polyhaven.com/files/{t}')
    for key, name in (('Diffuse', 'diff'), ('nor_gl', 'nor'), ('arm', 'arm')):
        if key not in f: return f'{t}: no {key}'
        get(f[key]['2k' if key != 'arm' else '1k']['jpg']['url'], f'{CACHE}/tex/{t}/{name}.jpg')

def model(m):
    f = get(f'https://api.polyhaven.com/files/{m}')
    g = f['gltf']['1k']['gltf']
    get(g['url'], f'{CACHE}/models/{m}/{m}.gltf')
    for rel, inc in g['include'].items():
        rel = os.path.normpath(rel)
        assert not rel.startswith(('..', '/')), rel
        get(inc['url'], f'{CACHE}/models/{m}/{rel}')

with cf.ThreadPoolExecutor(16) as ex:
    jobs = {ex.submit(tex, t): t for t in TEX} | {ex.submit(model, m): m for m in MODELS}
    bad = 0
    for j in cf.as_completed(jobs):
        try:
            r = j.result()
            if r: print(r); bad += 1
        except Exception as e: print('FAILED', jobs[j], repr(e)); bad += 1
    print('done', len(jobs), 'assets,', bad, 'problems')
