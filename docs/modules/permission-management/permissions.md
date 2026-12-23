# Permission Management Permissions

This module does not declare a first-party permission group.

Grant administration uses ABP permission providers (`R`, `U`, and other registered providers) through `IPermissionAppService`. Identity screens call that service. Resource permission lookups check the provider policy registered for that resource.
