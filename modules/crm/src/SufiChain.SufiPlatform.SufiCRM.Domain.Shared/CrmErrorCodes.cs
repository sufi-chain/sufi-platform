namespace SufiChain.SufiPlatform.SufiCRM;

public static class CrmErrorCodes
{
    public const string Namespace = "SufiChain.SufiPlatform.SufiCRM";

    public const string PipelineRequired = Namespace + ":PipelineRequired";
    public const string PipelineNameRequired = Namespace + ":PipelineNameRequired";
    public const string StagesRequired = Namespace + ":StagesRequired";
    public const string StageNotInPipeline = Namespace + ":StageNotInPipeline";
    public const string PipelineHasDeals = Namespace + ":PipelineHasDeals";
    public const string StageHasDeals = Namespace + ":StageHasDeals";
    public const string ActivityTargetRequired = Namespace + ":ActivityTargetRequired";
    public const string DealFeatureDisabled = Namespace + ":DealFeatureDisabled";
}
