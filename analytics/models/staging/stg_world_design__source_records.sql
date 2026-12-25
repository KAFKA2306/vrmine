-- Grain: one public source record behind a World Design spec (config/world-design/source-records.json).
with source_file as (
    select * from {{ source('world_design', 'source_records') }}
)
select
    record.id as record_id,
    record.source.source_type as source_type,
    record.source.canonical_url as canonical_url,
    record.source.title as source_title,
    record.source.creator as source_creator,
    cast(record.source.captured_at as date) as captured_on
from source_file, unnest(records) as t(record)
