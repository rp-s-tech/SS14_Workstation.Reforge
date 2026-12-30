using Robust.Client;

namespace Content.Client
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
#if SPRITE_MOUNT
            // First matching path wins. The sparse layer owns only changed files.
            ContentStart.StartLibrary(args, new GameControllerOptions
            {
                LoadContentResources = false,
                MountOptions = new()
                {
                    DirMounts =
                    {
                        "../../Content.Client/obj/SpriteMount/Modules",
                        "../../Content.Client/obj/SpriteMount/Layer",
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
