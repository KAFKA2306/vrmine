-- Grain: one item's production metrics (pages/io/items/<item_id>/factory-metrics.json).
-- The item id exists only in the file path, so the file is read here with filename=true.
with metrics as (
    select *
    from read_json_auto('../pages/io/items/*/factory-metrics.json', filename = true)
)
select
    regexp_extract(filename, '/items/([^/]+)/factory-metrics\.json$', 1) as item_id,
    production_seconds,
    manual_blender_touch_count,
    reusable_component_ratio,
    parts_count,
    common_components
from metrics
