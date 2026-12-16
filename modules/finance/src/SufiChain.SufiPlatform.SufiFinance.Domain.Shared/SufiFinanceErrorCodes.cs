namespace SufiChain.SufiPlatform.SufiFinance;

public static class SufiFinanceErrorCodes
{
    public const string Namespace = "SufiFinance";
    public const string CurrencyCodeAlreadyExists = Namespace + ":CurrencyCodeAlreadyExists";
    public const string CurrencyCannotReferenceItself = Namespace + ":CurrencyCannotReferenceItself";
    public const string InvalidCurrencyUnitRelationship = Namespace + ":InvalidCurrencyUnitRelationship";
    public const string CurrencyInUse = Namespace + ":CurrencyInUse";
    public const string AccountingCodeAlreadyExists = Namespace + ":AccountingCodeAlreadyExists";
    public const string AccountingNameRequired = Namespace + ":AccountingNameRequired";
    public const string AccountingAccountNotFound = Namespace + ":AccountingAccountNotFound";
    public const string AccountingDimensionNotFound = Namespace + ":AccountingDimensionNotFound";
    public const string AccountingParentNotFound = Namespace + ":AccountingParentNotFound";
    public const string AccountingParentInactive = Namespace + ":AccountingParentInactive";
    public const string AccountingAccountCannotBeItsOwnParent = Namespace + ":AccountingAccountCannotBeItsOwnParent";
    public const string AccountingAccountCannotMoveBelowDescendant = Namespace + ":AccountingAccountCannotMoveBelowDescendant";
    public const string AccountingAccountHasActiveChildren = Namespace + ":AccountingAccountHasActiveChildren";
    public const string AccountingDimensionValueNotFound = Namespace + ":AccountingDimensionValueNotFound";
    public const string AccountingDimensionHasActiveValues = Namespace + ":AccountingDimensionHasActiveValues";
    public const string AccountingJournalEntryNotEditable = Namespace + ":AccountingJournalEntryNotEditable";
    public const string AccountingJournalEntryRequiresLines = Namespace + ":AccountingJournalEntryRequiresLines";
    public const string AccountingJournalEntryMustBalance = Namespace + ":AccountingJournalEntryMustBalance";
    public const string AccountingJournalLineRequiresOneSide = Namespace + ":AccountingJournalLineRequiresOneSide";
    public const string AccountingJournalLineAmountMustBePositive = Namespace + ":AccountingJournalLineAmountMustBePositive";
    public const string AccountingFiscalPeriodInvalidDates = Namespace + ":AccountingFiscalPeriodInvalidDates";
    public const string AccountingFiscalPeriodNotOpen = Namespace + ":AccountingFiscalPeriodNotOpen";
    public const string AccountingFiscalPeriodCannotReopen = Namespace + ":AccountingFiscalPeriodCannotReopen";
    public const string AccountingJournalInactive = Namespace + ":AccountingJournalInactive";
    public const string AccountingAccountNotPostingAllowed = Namespace + ":AccountingAccountNotPostingAllowed";
    public const string AccountingAccountInactive = Namespace + ":AccountingAccountInactive";
    public const string AccountingEntryDateOutsideFiscalPeriod = Namespace + ":AccountingEntryDateOutsideFiscalPeriod";
    public const string AccountingSourceAlreadyPosted = Namespace + ":AccountingSourceAlreadyPosted";
    public const string AccountingPostingRuleNotFound = Namespace + ":AccountingPostingRuleNotFound";
    public const string AccountingPostingRuleInvalid = Namespace + ":AccountingPostingRuleInvalid";
}
