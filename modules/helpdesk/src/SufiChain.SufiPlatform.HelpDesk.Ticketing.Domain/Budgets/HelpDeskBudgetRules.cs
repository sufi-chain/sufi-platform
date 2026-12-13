using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public static class HelpDeskBudgetRules
{
    public static void EnsureBudget(
        decimal? moneyAmount,
        HelpDeskBudgetCurrency? currency,
        decimal? hourAmount,
        DateTime? periodStart,
        DateTime? periodEnd)
    {
        var hasMoney = moneyAmount.HasValue;
        var hasHours = hourAmount.HasValue;
        if (!hasMoney && !hasHours)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetNeedsMoneyOrHours);
        }

        if (hasMoney && moneyAmount!.Value <= 0)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetAmountInvalid);
        }

        if (hasHours && hourAmount!.Value <= 0)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetAmountInvalid);
        }

        if (hasMoney)
        {
            if (!currency.HasValue)
            {
                throw new BusinessException(TicketingErrorCodes.BudgetCurrencyRequired);
            }

            EnsureCurrency(currency.Value);
        }

        if (periodStart.HasValue && periodEnd.HasValue && periodEnd.Value < periodStart.Value)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetPeriodInvalid);
        }
    }

    public static void EnsureRate(
        decimal hourlyAmount,
        HelpDeskBudgetCurrency currency,
        DateTime? effectiveFrom,
        DateTime? effectiveTo)
    {
        if (hourlyAmount <= 0)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetRateInvalid);
        }

        EnsureCurrency(currency);
        if (effectiveFrom.HasValue && effectiveTo.HasValue && effectiveTo.Value < effectiveFrom.Value)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetRateWindowInvalid);
        }
    }

    public static void EnsureCurrency(HelpDeskBudgetCurrency currency)
    {
        if (!Enum.IsDefined(currency))
        {
            throw new BusinessException(TicketingErrorCodes.BudgetCurrencyRequired);
        }
    }

    public static bool Covers(DateTime? from, DateTime? to, DateTime at)
    {
        if (from.HasValue && at < from.Value)
        {
            return false;
        }

        if (to.HasValue && at > to.Value)
        {
            return false;
        }

        return true;
    }

    public static bool InEpic(Guid epicId, Guid? entryEpicId, Guid? entryTicketId) =>
        entryEpicId == epicId || entryTicketId == epicId;

    public static bool InBudgetScope(Guid? budgetEpicId, Guid? entryEpicId, Guid? entryTicketId) =>
        budgetEpicId == null || InEpic(budgetEpicId.Value, entryEpicId, entryTicketId);
}
