import json
from pathlib import Path
import numpy as np
import rasterio

# --- 1. EDIT THESE TWO PATHS FOR YOUR PC ---
INPUT_TIF = Path(r"C:\Users\ktroi\Downloads\Site01_final_adj_5mpp_surf.tif")
OUTPUT_JSON = Path(r"C:\Users\ktroi\Desktop\University\Portfolio\artemis\artemis\src\LunarBase.Web\wwwroot\data\shackleton-ridge.json")

# --- 2. SECTOR CONFIGURATION ---
GRID_SIZE = 25          # 25x25 tiles
TILE_METERS = 200.0     # 200 m per tile -> 5 km x 5 km playable sector
SOLAR_ELEV_DEG = 1.5    # Lunar South Pole axial tilt
SITE_NAME = "NASA LRO LOLA — Site01 Connecting Ridge (5 km)"
SOURCE_LABEL = "NASA GSFC PGDA LRO LOLA 5mpp LDEM (Site01)"


def compute_prebaked_shadow_arcs(full_dem: np.ndarray, pixel_size_m: float, center_r: int, center_c: int):
    """Vectorized 360° horizon raycast across the full GeoTIFF to capture distant ridge shadows."""
    rows, cols = full_dem.shape
    origin_h = float(full_dem[center_r, center_c])
    max_radius_px = min(4000, max(rows, cols))  # Up to 20 km radius at 5 m/px
    step_px = 8                                 # Sample every 40 m

    degs = np.arange(360, dtype=np.float64)
    rads = np.deg2rad(degs)
    dx = np.cos(rads)[:, None]     # +X = East (col+)
    dy = -np.sin(rads)[:, None]    # +Y = North (row- in raster coordinates)
    dists = np.arange(step_px, max_radius_px, step_px, dtype=np.float64)[None, :]

    r = np.rint(center_r + dy * dists).astype(np.int32)
    c = np.rint(center_c + dx * dists).astype(np.int32)
    valid = (r >= 0) & (r < rows) & (c >= 0) & (c < cols)

    r_safe = np.clip(r, 0, rows - 1)
    c_safe = np.clip(c, 0, cols - 1)
    h = full_dem[r_safe, c_safe]

    angles = np.degrees(np.arctan2(h - origin_h, dists * pixel_size_m))
    blocked = np.any(valid & ~np.isnan(h) & (angles > SOLAR_ELEV_DEG), axis=1)

    if bool(np.all(blocked)):
        return [{"startDeg": 0.0, "endDeg": 360.0}]

    arcs = []
    start = None
    for deg in range(360):
        if blocked[deg] and start is None:
            start = deg
        elif not blocked[deg] and start is not None:
            arcs.append({"startDeg": float(start), "endDeg": float(deg)})
            start = None
    if start is not None:
        arcs.append({"startDeg": float(start), "endDeg": 360.0})

    return arcs


def convert_geotiff(tif_path: Path, out_json_path: Path):
    if not tif_path.exists():
        raise FileNotFoundError(f"GeoTIFF not found: {tif_path}")

    print(f"Loading {tif_path.name}...")
    with rasterio.open(tif_path) as src:
        dem = src.read(1).astype(np.float64)
        if src.nodata is not None:
            dem[dem == src.nodata] = np.nan
        pixel_size_m = abs(src.transform.a)

    px_per_tile = int(round(TILE_METERS / pixel_size_m))
    crop_px = GRID_SIZE * px_per_tile

    rows, cols = dem.shape
    start_r = (rows - crop_px) // 2
    start_c = (cols - crop_px) // 2

    if start_r < 0 or start_c < 0:
        raise ValueError(f"GeoTIFF ({cols}x{rows} px) is smaller than required {crop_px}x{crop_px} px.")

    elevations, precomputed_arcs, hydrogen_hints, actual_ice, boulders = [], [], [], [], []
    rng = np.random.default_rng(seed=42)

    print(f"Processing {GRID_SIZE}x{GRID_SIZE} tiles ({GRID_SIZE * TILE_METERS / 1000:.1f} km sector)...")
    # Flip Y so y=0 is South and y=GRID_SIZE-1 is North (matching C# GridCoord)
    for y in range(GRID_SIZE):
        r0 = start_r + (GRID_SIZE - 1 - y) * px_per_tile
        r1 = r0 + px_per_tile
        row_elev, row_arcs, row_hints, row_ice, row_boulders = [], [], [], [], []

        for x in range(GRID_SIZE):
            c0 = start_c + x * px_per_tile
            c1 = c0 + px_per_tile
            patch = dem[r0:r1, c0:c1]

            row_elev.append(round(float(np.nanmean(patch)), 1))

            arcs = compute_prebaked_shadow_arcs(dem, pixel_size_m, r0 + px_per_tile // 2, c0 + px_per_tile // 2)
            row_arcs.append(arcs)

            blocked_deg = sum(a["endDeg"] - a["startDeg"] for a in arcs)
            if blocked_deg >= 355.0:
                row_hints.append("High")
                row_ice.append(round(float(rng.uniform(4.0, 8.0)), 1))
            elif blocked_deg >= 300.0:
                row_hints.append("Medium")
                row_ice.append(round(float(rng.uniform(0.8, 3.0)), 1))
            else:
                row_hints.append("None")
                row_ice.append(0.0)

            row_boulders.append(bool(rng.random() < 0.10))

        elevations.append(row_elev)
        precomputed_arcs.append(row_arcs)
        hydrogen_hints.append(row_hints)
        actual_ice.append(row_ice)
        boulders.append(row_boulders)

        if (y + 1) % 5 == 0:
            print(f"  Row {y + 1}/{GRID_SIZE} complete")

    # Pick the flattest sunlit tile near the center as the default touchdown site
    elev_arr = np.array(elevations)
    best_coord = {"x": GRID_SIZE // 2, "y": GRID_SIZE // 2}
    best_score = float("inf")
    for y in range(2, GRID_SIZE - 2):
        for x in range(2, GRID_SIZE - 2):
            blocked_deg = sum(a["endDeg"] - a["startDeg"] for a in precomputed_arcs[y][x])
            if blocked_deg > 180.0:
                continue
            dz = abs(elev_arr[y, x + 1] - elev_arr[y, x - 1]) + abs(elev_arr[y + 1, x] - elev_arr[y - 1, x])
            if dz < best_score:
                best_score = dz
                best_coord = {"x": x, "y": y}

    boulders[best_coord["y"]][best_coord["x"]] = False

    dataset = {
        "name": SITE_NAME,
        "source": SOURCE_LABEL,
        "width": GRID_SIZE,
        "height": GRID_SIZE,
        "tileSizeMeters": TILE_METERS,
        "defaultBaseCoord": best_coord,
        "elevations": elevations,
        "precomputedBlockedArcs": precomputed_arcs,
        "hydrogenHints": hydrogen_hints,
        "actualIceWeightPercent": actual_ice,
        "boulderHazards": boulders,
    }

    out_json_path.parent.mkdir(parents=True, exist_ok=True)
    with open(out_json_path, "w", encoding="utf-8") as f:
        json.dump(dataset, f, separators=(",", ":"))

    size_kb = out_json_path.stat().st_size / 1024.0
    print(f"Done! Saved {out_json_path} ({size_kb:.1f} KB)")
    print(f"Default landing tile: ({best_coord['x']}, {best_coord['y']})")


if __name__ == "__main__":
    convert_geotiff(INPUT_TIF, OUTPUT_JSON)