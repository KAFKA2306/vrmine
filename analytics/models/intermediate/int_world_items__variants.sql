-- Grain: one variant of one item. Unnests the raw variants array of each item spec.
-- A variant without material_overrides is a plain variant, so its override count is 0.
select
    item_id,
    json_extract_string(variant, '$.id') as variant_id,
    coalesce(len(json_keys(json_extract(variant, '$.material_overrides'))), 0) as material_override_count
from {{ ref('stg_world_items__item_specs') }},
    unnest(from_json(variants_json, '["json"]')) as t(variant)
