-- Grain: one 3D item spec (config/world-items/<id>.json).
-- Read as raw JSON: read_json_auto would merge material_overrides keys across all items into one
-- struct and corrupt per-variant facts, so every field is extracted with an explicit JSON path.
with raw_specs as (
    select json
    from read_json_objects('../config/world-items/*.json')
)
select
    json_extract_string(json, '$.id') as item_id,
    json_extract_string(json, '$.family') as family,
    json_extract_string(json, '$.display_name') as display_name,
    json_extract_string(json, '$.unity_status') as unity_status,
    json_extract_string(json, '$.vrchat_status') as vrchat_status,
    json_extract_string(json, '$.booth_status') as booth_status,
    json_extract_string(json, '$.license.status') as license_status,
    json_extract_string(json, '$.license.name') as license_name,
    json_extract_string(json, '$.price_hypothesis.currency') as price_currency,
    cast(json_extract(json, '$.price_hypothesis.single') as integer) as price_single,
    cast(json_extract(json, '$.price_hypothesis.mini_set_target') as integer) as price_mini_set_target,
    cast(json_extract(json, '$.dimensions_m[0]') as double) as width_m,
    cast(json_extract(json, '$.dimensions_m[1]') as double) as depth_m,
    cast(json_extract(json, '$.dimensions_m[2]') as double) as height_m,
    json_array_length(json, '$.parts') as spec_part_count,
    json_extract(json, '$.variants') as variants_json
from raw_specs
