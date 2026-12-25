-- Grain: one sales package (config/world-items/packages/index.json).
with index_file as (
    select * from {{ source('world_items', 'package_index') }}
)
select
    package.id as package_id,
    package.kind as package_kind,
    package.display_name as package_display_name,
    package.world_design as world_design_id,
    package.items as item_ids
from index_file, unnest(packages) as t(package)
