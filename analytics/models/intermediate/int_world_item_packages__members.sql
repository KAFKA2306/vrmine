-- Grain: one item inside one sales package. Unnests the items array of each package.
select
    package_id,
    package_kind,
    world_design_id,
    item_id
from {{ ref('stg_world_items__packages') }}, unnest(item_ids) as t(item_id)
