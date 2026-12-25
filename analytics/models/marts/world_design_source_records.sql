-- Grain: one public source record (VRChat world or BOOTH product) behind the World Design specs.
select
    record_id,
    source_type,
    canonical_url,
    source_title,
    source_creator,
    captured_on
from {{ ref('stg_world_design__source_records') }}
