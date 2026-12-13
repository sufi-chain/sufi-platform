using SufiChain.SufiPlatform.SufiFinance.Localization; using SufiChain.SufiPlatform.SufiFinance.Permissions; using SufiChain.SufiPlatform.UI.Navigation;
namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Menus;
public class SufiFinanceMenuContributor : IMenuContributor
{
 public Task ConfigureMenuAsync(MenuConfigurationContext context)
 {
 if(context.Menu.Name!=StandardMenus.Main)return Task.CompletedTask;
  var l=context.GetLocalizer<SufiFinanceResource>();
  var root=context.Menu.Items.FirstOrDefault(x=>x.Name==SufiFinanceMenus.GroupName)
      ??new ApplicationMenuItem(SufiFinanceMenus.GroupName,l["Menu:SufiFinance"],icon:"wallet",order:60);
  if(!context.Menu.Items.Contains(root))context.Menu.AddItem(root);
  root.RequirePermissions(SufiFinanceAccountingPermissions.View);
  root.AddItem(new ApplicationMenuItem(SufiFinanceMenus.Accounting,l["Menu:SufiFinance.Accounting"],url:"/panel/finance/accounting",icon:"book-open",order:1).RequirePermissions(SufiFinanceAccountingPermissions.View));
  var setup=context.Menu.GetAdministration().Items.FirstOrDefault(x=>x.Name=="SufiFinance.Setup")
      ??new ApplicationMenuItem("SufiFinance.Setup",l["Menu:SufiFinance"],icon:"wallet",order:8){IsCollapsed=false};
  if(!context.Menu.GetAdministration().Items.Contains(setup))context.Menu.GetAdministration().AddItem(setup);
  setup.AddItem(new ApplicationMenuItem(SufiFinanceMenus.Currencies,l["Menu:SufiFinance.Currencies"],url:"/panel/admin/finance/currencies",icon:"coins",order:1).RequirePermissions(SufiFinancePermissions.Currencies.Default));
  setup.AddItem(new ApplicationMenuItem(SufiFinanceMenus.AccountingSetup,l["Menu:SufiFinance.Accounting.Setup"],url:"/panel/admin/finance/accounting/setup",icon:"settings",order:2).RequirePermissions(SufiFinanceAccountingPermissions.View));
  var portal=context.Menu.GetPortal();
  var portalFinance=portal.Items.FirstOrDefault(x=>x.Name==SufiFinanceMenus.PortalGroupName)
      ??new ApplicationMenuItem(SufiFinanceMenus.PortalGroupName,l["Menu:SufiFinance"],icon:"wallet",order:60);
  if(!portal.Items.Contains(portalFinance))portal.AddItem(portalFinance);
  return Task.CompletedTask;
 }
}
