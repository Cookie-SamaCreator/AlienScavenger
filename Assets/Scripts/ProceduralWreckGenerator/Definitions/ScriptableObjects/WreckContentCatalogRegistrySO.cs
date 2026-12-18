using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

[CreateAssetMenu(
    fileName = "PWGContentCatalogRegistry",
    menuName = "SpaceScavenger/PWG/Content Catalog Registry")]
public sealed class WreckContentCatalogRegistrySO : ScriptableObject
{
    [SerializeField] private List<WreckContentCatalogSO> catalogs = new();

    public WreckContentCatalogSO Resolve(
        StructureType structureType,
        CivilizationType civilization,
        EnvironmentType environment)
    {
        var matches = new List<WreckContentCatalogSO>();
        if (catalogs != null)
        {
            foreach (WreckContentCatalogSO catalog in catalogs)
            {
                if (catalog == null ||
                    catalog.CivilizationType != civilization ||
                    catalog.Environment == null ||
                    catalog.Environment.EnvironmentType != environment ||
                    !catalog.Environment.AllowedStructures.Contains(structureType))
                {
                    continue;
                }

                matches.Add(catalog);
            }
        }

        if (matches.Count == 1)
            return matches[0];

        string filters =
            structureType + " / " + civilization + " / " + environment;
        if (matches.Count == 0)
        {
            throw new InvalidOperationException(
                "No PWG content catalog in registry '" + name +
                "' matches " + filters + ".");
        }

        var names = new StringBuilder();
        foreach (WreckContentCatalogSO match in matches)
        {
            if (names.Length > 0)
                names.Append(", ");
            names.Append(match.name);
        }

        throw new InvalidOperationException(
            "Multiple PWG content catalogs in registry '" + name +
            "' match " + filters + ": " + names + ".");
    }
}
