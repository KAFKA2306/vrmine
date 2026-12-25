-- Grain: one item inside one sales package.
select
    package_id,
    package_kind,
    world_design_id,
    item_id
from {{ ref('int_world_item_packages__members') }}
