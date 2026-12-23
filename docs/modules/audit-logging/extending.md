# Extending Audit Logging

- Depend on the audit-logging module class for the layer you are extending.
- Add custom audit contributors in the host or in your module.
- Keep product-specific audit presentation in your module. Do not add product columns to the audit-logging module.
- Add permissions in your own permission definition provider. Do not copy the `SufiAuditLogging` group into another module.
