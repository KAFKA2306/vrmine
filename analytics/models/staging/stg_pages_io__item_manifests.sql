-- Grain: one item's build manifest (pages/io/items/<item_id>/manifest.json).
select
    id as item_id,
    spec_sha256,
    blender,
    units,
    parts_count,
    triangles,
    dimensions_m_actual[1] as width_m,
    dimensions_m_actual[2] as depth_m,
    dimensions_m_actual[3] as height_m,
    unity_status,
    vrchat_status,
    booth_status
from {{ source('pages_io', 'item_manifests') }}
