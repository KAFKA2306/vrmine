-- Grain: one variant of one 3D item.
select
    item_id,
    variant_id,
    material_override_count
from {{ ref('int_world_items__variants') }}
