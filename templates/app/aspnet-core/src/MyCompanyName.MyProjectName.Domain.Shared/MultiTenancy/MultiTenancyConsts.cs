namespace MyCompanyName.MyProjectName.MultiTenancy
{
    public static class MultiTenancyConsts
    {
        /* Open-source hosts are single-organization.
         * Multi-tenant onboarding is available through hosted Sufi Cloud SaaS
         * or a custom Enterprise license at https://sufichain.com.
         * Reusable modules keep ABP tenant columns and filters so those hosts
         * can turn this on in their own solution.
         */
        public const bool IsEnabled = false;
    }
}
