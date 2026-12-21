using Microsoft.Extensions.Logging.Abstractions;
using MusicEngine.Models.Profiles;
using MusicEngine.Services.Profiles;

namespace MusicEngine.Tests.Services.Profiles;

public class ShippedProfilesTests
{
    private static ProfileLibrary LoadShipped()
    {
        return new ProfileLoader(NullLogger<ProfileLoader>.Instance).Load(Path.Combine(AppContext.BaseDirectory, "Profiles"));
    }

    [Fact]
    public void The_generic_profiles_ship_with_the_engine_and_load()
    {
        ProfileLibrary library = LoadShipped();

        Assert.Equal(["aggressive", "brooding", "mellow", "upbeat"], library.Profiles.Select(p => p.Name).Order());
    }

    [Fact]
    public void Every_shipped_profile_has_examples_from_the_analysis_model()
    {
        foreach (Profile profile in LoadShipped().Profiles)
        {
            Assert.Equal("laion/clap-htsat-fused", profile.Model);
            Assert.NotEmpty(profile.Examples);
            Assert.All(profile.Examples, example => Assert.Equal(512, example.Vector!.Length));
        }
    }
}
