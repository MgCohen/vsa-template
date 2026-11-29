using Umpire.Hosts.Web;
using Umpire.Kernels;
using Notes.Host;

return await AppBuilder<NotesApp>.WithHost(new WebHost(args)).Run();
