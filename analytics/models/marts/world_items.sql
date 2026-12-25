-- Grain: one 3D item. Joins the authored spec with its build manifest, production metrics,
-- variants and package memberships. This is the single table to read for item facts.
with specs as (
    select * from {{ ref('stg_world_items__item_specs') }}
),
manifests as (
    select * from {{ ref('stg_pages_io__item_manifests') }}
),
metrics as (
    select * from {{ ref('stg_pages_io__item_factory_metrics') }}
),
variant_counts as (
    select item_id, count(*) as variant_count
    from {{ ref('int_world_items__variants') }}
    group by item_id
),
package_counts as (
    select item_id, count(distinct package_id) as package_count
    from {{ ref('int_world_item_packages__members') }}
    group by item_id
)
select
    specs.item_id,
    specs.family,
    specs.display_name,
    specs.unity_status,
    specs.vrchat_status,
    specs.booth_status,
    specs.license_status,
    specs.price_currency,
    specs.price_single,
    specs.price_mini_set_target,
    specs.width_m,
    specs.depth_m,
    specs.height_m,
    specs.spec_part_count,
    manifests.spec_sha256,
    manifests.triangles,
    manifests.parts_count as built_part_count,
    metrics.production_seconds,
    metrics.manual_blender_touch_count,
    metrics.reusable_component_ratio,
    coalesce(variant_counts.variant_count, 0) as variant_count,
    coalesce(package_counts.package_count, 0) as package_count
from specs
left join manifests using (item_id)
left join metrics using (item_id)
left join variant_counts using (item_id)
left join package_counts using (item_id)
