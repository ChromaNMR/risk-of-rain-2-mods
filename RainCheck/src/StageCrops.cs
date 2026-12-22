// Which strip of each stage's picture a run in the list shows. Picked by eye, since the middle often misses what makes a stage
// recognisable. A run's details show more of the picture, centred on the same strip.
using System.Collections.Generic;
using UnityEngine;

namespace RainCheck
{
    static class StageCrops
    {
        // By the picture's name, since stages can share one: every Simulacrum stage uses the Void Fields picture. The number is how
        // far down the strip starts, from 0 at the picture's top to 1 at its bottom.
        static readonly Dictionary<string, float> tops = new Dictionary<string, float>
        {
            { "texBlackbeachPreview", 0.1195f },
            { "TexVillagenightPreview", 0.417f },
            { "TexVillagePreview", 0.2663f },
            { "texSnowyforestPreview", 0.5183f },
            { "texGolemplainsPreview", 0.2127f },
            { "texLakesPreview", 0.7484f },
            { "texLakesNightPreview", 0.6849f },
            { "texGoolakePreview", 0.4726f },
            { "texAncientLoftPreview", 0.4905f },
            { "texNestPreview", 0.6029f },
            { "texLemurianTemplePreview", 0.4587f },
            { "texFoggyswampPreview", 0.3456f },
            { "texFungalPreview", 0.0262f },
            { "texHabitatFallPreview", 0.431f },
            { "texIronAlluviumPreview", 0.7008f },
            { "texIronAlluvium2Preview", 0.7457f },
            { "texFrozenwallPreview", 0.3496f },
            { "texWispgraveyardPreview", 0.4667f },
            { "texSulfurPoolsPreview", 0.6234f },
            { "texMirePreview", 0.1829f },
            { "texHabitatPreview", 0.5758f },
            { "texDampcavePreview", 0.4548f },
            { "texConduitCanyonPreview", 0.8103f },
            { "texSanctumPreview", 0.4845f },
            { "texRepurposedCraterPreview", 0.4488f },
            { "texShipgraveyardPreview", 0.5381f },
            { "texRootjunglePreview", 0.3655f },
            { "texHelminthRoostPreview", 0.4687f },
            { "texSkymeadowPreview", 0.4607f },
            { "texMysterySpacePreview", 0.3258f },
            { "texLimboPreview", 0.5222f },
            { "texBazaarPreview", 0.3814f },
            { "texArtifactworldPreview", 0.298f },
            { "texArtifactWorld01Preview", 0.4488f },
            { "texArtifactWorld02Preview", 0.2802f },
            { "texArtifactWorld03Preview", 0.4091f },
            { "texMoonPreview", 0.0183f },
            { "texComputationalExchangePreview", 0.4786f },
            { "texGoldshoresPreview", 0.8103f },
            { "texSolusWebPreview", 0.2576f },
            { "texPrimeMeridianPreview", 0.1929f },
            { "texSolutionalHauntPreviewB", 0.3895f },
            { "texChampRushPreview", 0.3635f },
            { "texUltimaPreview", 0.5401f },
            { "texVoidRaidPreview", 0.7564f },
            { "texArenaPreview", 0.3179f },
            { "texVoidStagePreview", 0.2226f },
            { "texSoul1Preview", 0.3595f },
            { "texSad1Preview", 0.3774f },
            { "texSurv1Preview", 0.5202f },
        };

        // Where the bottom edge of what shows is, measured up from the picture's bottom as Unity does. strip, share: how much of the
        // picture's height a run in the list shows, and how much shows here. A stage not listed, from a game update or another mod, shows its middle.
        public static float Bottom(string picture, float strip, float share)
        {
            float top;
            return tops.TryGetValue(picture, out top) ? Mathf.Clamp(1f - top - (strip + share) / 2f, 0f, 1f - share) : (1f - share) / 2f;
        }
    }
}
