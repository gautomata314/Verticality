// Checks the game internals Verticality depends on. Run against each new game version:
//   dotnet run --project tests
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

string game = Environment.GetEnvironmentVariable("VINTAGE_STORY")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vintagestory");
AssemblyLoadContext.Default.Resolving += (ctx, name) =>
    new[] { "", "Lib", "Mods" }.Select(d => Path.Combine(game, d, name.Name + ".dll")).Where(File.Exists).Select(ctx.LoadFromAssemblyPath).FirstOrDefault();
return Checks.Run();

static class Checks
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Run()
    {
        int failed = 0;
        void Check(string name, bool ok) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + name); if (!ok) failed++; }

        // Same rotation as PModuleGrab.DoApply: walking into the wall must climb, away must descend, sideways neither.
        foreach (BlockFacing face in BlockFacing.HORIZONTALS)
        {
            double Climb(Vec3d walk) => -walk.RotatedCopy(face.HorizontalAngleIndex * GameMath.PIHALF).X;
            Vec3d n = face.Normald;
            Check($"{face.Code}: into wall climbs", Math.Abs(Climb(new Vec3d(-n.X, 0, -n.Z)) - 1) < 1e-4);
            Check($"{face.Code}: away descends", Math.Abs(Climb(new Vec3d(n.X, 0, n.Z)) + 1) < 1e-4);
            Check($"{face.Code}: sideways is level", Math.Abs(Climb(new Vec3d(n.Z, 0, n.X))) < 1e-4);
        }

        // ClimbPatch reads this private field by name; the compiler can't catch a rename.
        FieldInfo f = null;
        for (Type t = typeof(Vintagestory.GameContent.EntityBehaviorPlayerPhysics); t != null && f == null; t = t.BaseType)
            f = t.GetField("physicsModules", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Check($"physicsModules field: {f?.FieldType}", f?.FieldType == typeof(List<PModule>));

        Console.WriteLine(failed == 0 ? "All checks passed." : $"{failed} failed.");
        return failed;
    }
}
