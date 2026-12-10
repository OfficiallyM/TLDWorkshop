using TLDWorkshop.Cli;
using Velopack;

// Needed before the client can update itself. An ordinary command must never apply a waiting update, which would close the app.
VelopackApp.Build().SetAutoApplyOnStartup(false).Run();

return await CommandTree.Create().Parse(args).InvokeAsync();
