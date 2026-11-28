using Umpire.Hosts.Web;
using SessionNotes.Host;

return await new SessionNotesApp().Run(new WebHost(args));
