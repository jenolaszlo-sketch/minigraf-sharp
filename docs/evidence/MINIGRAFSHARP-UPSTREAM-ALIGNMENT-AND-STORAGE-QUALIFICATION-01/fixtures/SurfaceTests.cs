using MinigrafSharp;
using Xunit;

namespace MinigrafSharp.MutationTests;

// The native loaders cache a successfully loaded handle for process lifetime,
// so failure-path assertions run first, in deterministic order, inside one
// test method. A failed load must not cache anything, so the later success
// assertions then exercise the real 2.0.12 natives.
public class SurfaceTests
{
    private const string Staging =
        @"C:\Users\Laszlos\source\repos\minigraf-sharp\native\staging\win-x64";

    [Fact]
    public void LoadersAndSurface_ArePinnedTo212()
    {
        string missing = Path.Combine(Path.GetTempPath(),
            "minigraf-missing-" + Guid.NewGuid().ToString("N"));

        // 1. Missing owned shim: fail closed with the pinned identity in the message.
        Environment.SetEnvironmentVariable("MINIGRAFSHARP_SHIM_NATIVE_PATH", missing);
        var shimEx = Assert.Throws<MinigrafNativeLoadException>(
            () => MinigrafPreparedDatabase.OpenMemory());
        Assert.Contains("pinned shim ABI 0.1.0", shimEx.Message);
        Assert.Contains("source revision 2", shimEx.Message);
        Assert.Contains("over Minigraf 2.0.12", shimEx.Message);
        Assert.Contains("8ef9d46c6b3d0023cea7a9a4613f20032d484866", shimEx.Message);

        // 2. Missing official native: fail closed naming the pinned minigraf-c line.
        Environment.SetEnvironmentVariable("MINIGRAFSHARP_NATIVE_PATH", missing);
        var nativeEx = Assert.Throws<MinigrafNativeLoadException>(
            () => MinigrafDatabase.OpenMemory());
        Assert.Contains("2.0.12", nativeEx.Message);

        // 3. Point both loaders at the staged 2.0.12 artifacts.
        Environment.SetEnvironmentVariable("MINIGRAFSHARP_SHIM_NATIVE_PATH",
            Path.Combine(Staging, "minigrafsharp_shim.dll"));
        Environment.SetEnvironmentVariable("MINIGRAFSHARP_NATIVE_PATH",
            Path.Combine(Staging, "minigraf.dll"));

        var id = MinigrafRuntimeIdentity.Current;
        Assert.Equal("2.0.12", id.CoreVersion);
        Assert.Equal("0.1.0", id.ShimAbiVersion);
        Assert.Equal(2, id.ShimSourceRevision);
        Assert.Equal("8ef9d46c6b3d0023cea7a9a4613f20032d484866", id.CoreCommit);
        Assert.Equal("0.1.0-preview.6", id.PackageVersion);

        // 4. Official open failure message names the pinned C line.
        string impossible = Path.Combine(missing, "sub", "db.graph");
        var openEx = Assert.Throws<MinigrafOpenException>(
            () => MinigrafDatabase.Open(impossible));
        Assert.Contains("minigraf-c v2.0.12", openEx.Message);
        Assert.DoesNotContain("v2.0.7", openEx.Message);
        Assert.Contains(impossible, openEx.Message);
        Assert.Contains("so no further native diagnostic is available.", openEx.Message);

        // 5. Basic round trips on both surfaces.
        using (var official = MinigrafDatabase.OpenMemory())
        {
            official.Execute("(transact [[:a :v 1]])");
            official.Checkpoint();
            Assert.Contains("1", official.ExecuteRaw("(query [:find ?v :where [:a :v ?v]])"));
        }

        using (var db = MinigrafPreparedDatabase.OpenMemory())
        {
            db.Execute("(transact [[:a :name \"Alice\"]])");
            var result = Assert.IsType<MinigrafQueryResult>(
                db.Execute("(query [:find ?n :where [:a :name ?n]])"));
            Assert.Single(result.Rows);
            Assert.Equal("Alice", result.Rows[0][0].GetString());
        }
    }
}
