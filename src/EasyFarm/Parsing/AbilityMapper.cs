using System;
using System.Linq;
using FFXI.Memory;

namespace EasyFarm.Parsing
{
    public class AbilityMapper
    {
        public Ability Map(EliteAPI.IAbility ability)
        {
            return new Ability
            {
                English = ability.Name?.FirstOrDefault() ?? "",
                Distance = ability.Range,
                Index = ability.TimerID,
                Prefix = ability.TimerID == 900 ? "/weaponskill" : "/jobability",
                TpCost = ability.TimerID == 900 ? 1000 : ability.TP,
                TargetType = (TargetType) ability.ValidTargets,
                AbilityType = GetAbilityType(ability)
            };
        }

        private AbilityType GetAbilityType(EliteAPI.IAbility ability)
        {
            FFXI.Memory.AbilityType abilityType = (FFXI.Memory.AbilityType)ability.Type;

            switch (abilityType)
            {
                case FFXI.Memory.AbilityType.Job:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.General:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.BloodPactRage:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Corsair:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.CorsairShot:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.BloodPactWard:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Samba:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Waltz:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Step:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Florish1:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Scholar:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Jig:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Flourish2:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Flourish3:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Pet:
                    return AbilityType.Pet;
                case FFXI.Memory.AbilityType.Monster:
                    return AbilityType.Monsterskill;
                case FFXI.Memory.AbilityType.Weapon:
                    return AbilityType.Weaponskill;
                case FFXI.Memory.AbilityType.Weaponskill:
                    return AbilityType.Weaponskill;
                case FFXI.Memory.AbilityType.Trait:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Rune:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Ward:
                    return AbilityType.Jobability;
                case FFXI.Memory.AbilityType.Effusion:
                    return AbilityType.Jobability;
            }

            return AbilityType.Unknown;
        }
    }
}