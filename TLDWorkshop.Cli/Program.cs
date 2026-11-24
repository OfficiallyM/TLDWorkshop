using TLDWorkshop.Cli;

return await CommandTree.Create().Parse(args).InvokeAsync();
