# Extending Background Jobs

- Depend on the jobs module class for the layer you are extending.
- Define product jobs as ABP background jobs in your own module.
- Use the jobs UI to inspect and retry stored jobs.
- Add permissions in your own permission definition provider. Do not copy the `SufiBackgroundJobs` group into another module.
