using Robust.Server;

namespace Content.Server
{
    internal static class Program
    {
        public static void Main(string[] args)
        {
#if SPRITE_MOUNT
            // First matching path wins. The sparse layer owns only changed files.
            ContentStart.StartLibrary(args, new ServerOptions
            {
                LoadContentResources = false,
                MountOptions = new()
                {
                    DirMounts =
                    {
                        "../../Content.Server/obj/SpriteMount/Modules",
                        "../../Content.Server/obj/SpriteMount/Layer",
                        "../../Resources",
                    },
                },
            });
#else
            ContentStart.Start(args);
#endif
        }
    }
}
