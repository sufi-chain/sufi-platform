# Extending Tenant Management

- Depend on the tenants module class for the layer you are extending.
- Add tenant fields in your own module. Do not add product columns to the tenants module.
- Use `ITenantAppService` for host administration and `ITenantLookupAppService` for lookup.
- Add permissions in your own permission definition provider. Do not copy the `SufiTenants` group into another module.
