using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.DeltaAmmo;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 21)]
public sealed class Crafts(HideoutTable hideout, TemplateTable templates) : IOnLoad
{
    private const string Whisper = "6196365d58ef8c428c287da1";
    private const string Bcp = "5fbe3ffdf8b6a877a729ea82";
    private const string M855 = "54527a984bdc2d4e668b4567";
    private const string Blue = "590c5a7286f7747884343aea";
    private const string Green = "5d6fc78386f77449d825f9dc";
    private const string Red = "5d6fc87386f77449db3db94e";

    private static Requirement Ingredient(string tpl, int count) =>
        new()
        {
            Type = "Item",
            TemplateId = tpl,
            Count = count,
            IsEncoded = false,
            IsFunctional = false,
            IsSpawnedInSession = false,
        };

    internal static void Register(List<HideoutProduction> recipes, TemplateTable items)
    {
        foreach (var r in Catalog.Rounds)
        {
            if (!items.Items.ContainsKey(r.Id))
                continue;
            var (input, powder, count, seconds) = r.Short switch
            {
                "V SUB" => (Whisper, Blue, 150, 3600),
                "BCP SUB" => (Whisper, Blue, 100, 7200),
                "CT" => ("56d59d3ad2720bdb418b4577", Red, 100, 7200),
                "7N30" => ("5c925fa22e221601da359b7b", Green, 60, 14400),
                "TTV" => (Bcp, Green, 60, 14400),
                "APC+" => (M855, Red, 80, 10800),
                "DVC12 +P" => ("6a07208057b2695f9d001e63", Green, 60, 14400),
                _ => (r.Donor, r.Level == 4 ? Green : r.Level == 3 ? Red : Blue, r.Pack, 3600 * (r.Level - 1)),
            };
            string id = "df50000000000" + r.Source;
            if (recipes.Any(x => x.Id == id))
                continue;
            if (!items.Items.ContainsKey(input))
            {
                Console.WriteLine($"[Hawks Delta] Missing input {input} for {r.Short}");
                continue;
            }
            recipes.Add(
                new HideoutProduction
                {
                    Id = id,
                    AreaType = (HideoutAreas)10,
                    EndProduct = r.Id,
                    ProductionTime = seconds,
                    Count = count,
                    ProductionLimitCount = 0,
                    Continuous = false,
                    Locked = false,
                    IsEncoded = false,
                    IsCodeProduction = false,
                    NeedFuelForAllProductionTime = false,
                    Requirements =
                    [
                        new()
                        {
                            Type = "Area",
                            AreaType = 10,
                            RequiredLevel = r.Level - 1,
                        },
                        Ingredient(input, count),
                        Ingredient(powder, 1),
                        new() { Type = "Tool", TemplateId = "590c2e1186f77425357b6124" },
                    ],
                }
            );
            Console.WriteLine($"[Hawks Delta] Workbench {r.Level - 1} {r.Short} x{count}");
        }
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Register(
            hideout.Production.Recipes ?? throw new InvalidDataException("Missing SPT recipes"),
            templates
        );
        return Task.CompletedTask;
    }
}
