// ///////////////////////////////////////////////////////////////////
// This file is a part of EasyFarm for Final Fantasy XI
// Copyright (C) 2013-2017 Mykezero
// 
// EasyFarm is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// EasyFarm is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// If not, see <http://www.gnu.org/licenses/>.
// ///////////////////////////////////////////////////////////////////
using System;
using System.Collections.Generic;
using System.Linq;
using FFXI.Memory;
using MemoryAPI;

namespace EasyFarm.Parsing
{
    /// <summary>
    ///     Looks up spells, abilities and items by name.
    /// </summary>
    public class AbilityService
    {
        /// <summary>
        ///     Item ids are 16-bit; spell and ability ids are far smaller.
        /// </summary>
        private const int ResourceCount = 65536;

        public List<Ability> Resources { get; set; } = new List<Ability>();

        /// <summary>
        ///     Loads all resources known to the memory library.
        /// </summary>
        public AbilityService(IMemoryAPI api)
        {
            if (api == null) return;
            Resources = LoadResources(api);
        }

        private List<Ability> LoadResources(IMemoryAPI api)
        {
            List<Ability> resources = new List<Ability>();

            SpellMapper spellMapper = new SpellMapper();
            AbilityMapper abilityMapper = new AbilityMapper();
            ItemMapper itemMapper = new ItemMapper();

            for (Int32 i = 0; i < ResourceCount; i++)
            {
                EliteAPI.IItem item = api.Resource.GetItem(i);
                EliteAPI.ISpell spell = api.Resource.GetSpell(i);
                EliteAPI.IAbility ability = api.Resource.GetAbility(i);

                // Unused ids are returned as blank entries.
                if (HasName(item?.Name))
                    resources.Add(itemMapper.Map(item));
                if (HasName(spell?.Name))
                    resources.Add(spellMapper.Map(spell));
                if (HasName(ability?.Name))
                    resources.Add(abilityMapper.Map(ability));
            }

            return resources;
        }

        private static bool HasName(string[] names)
        {
            return !string.IsNullOrWhiteSpace(names?.FirstOrDefault());
        }

        public IEnumerable<Ability> GetAbilitiesWithName(String abilityName)
        {
            if (IsRangedCommand(abilityName))
                return RangedCommand();
            else
                return Resources.Where(x => x.English.Equals(abilityName, StringComparison.CurrentCultureIgnoreCase))
                    .ToList();
        }

        private IEnumerable<Ability> RangedCommand()
        {
            return new[]
            {
                new Ability()
                {
                    AbilityType = AbilityType.Range,
                    TargetType = TargetType.Enemy,
                    Prefix = "/range",
                    English = "Ranged"
                }
            };
        }

        private Boolean IsRangedCommand(String abilityName)
        {
            return String.Equals(abilityName, "Ranged", StringComparison.InvariantCultureIgnoreCase);
        }
    }
}