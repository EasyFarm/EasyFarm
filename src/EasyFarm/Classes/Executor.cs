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
using EasyFarm.Parsing;
using EasyFarm.UserSettings;
using MemoryAPI;
using StatusEffect = MemoryAPI.StatusEffect;

namespace EasyFarm.Classes
{   
    public class Executor
    {
        private readonly IMemoryAPI _fface;

        public Executor(IMemoryAPI fface)
        {
            _fface = fface;
        }

        public void UseActions(IEnumerable<BattleAbility> actions)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));

            foreach (var action in actions.ToList())
            {
                if (!ActionFilters.BuffingFilter(_fface, action))
                {
                    continue;
                }

                if (!CastSpell(action)) continue;

                action.Usages++;
                action.LastCast = DateTime.Now.AddSeconds(action.Recast);

                TimeWaiter.Pause(Config.Instance.GlobalCooldown);
            }
        }

        public void UseBuffingActions(IEnumerable<BattleAbility> actions)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));

            var castables = actions.ToList();

            while (castables.Count > 0)
            {
                foreach (var action in castables.ToList())
                {
                    if (!ActionFilters.BuffingFilter(_fface, action))
                    {
                        castables.Remove(action);
                        continue;
                    }

                    if (!CastSpell(action)) continue;

                    castables.Remove(action);
                    action.Usages++;
                    action.LastCast = DateTime.Now.AddSeconds(action.Recast);

                    TimeWaiter.Pause(Config.Instance.GlobalCooldown);
                }
            }
        }   

        public void UseTargetedActions(IEnumerable<BattleAbility> actions, IUnit target)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));
            if (target == null) throw new ArgumentNullException(nameof(target));

            foreach (var action in actions)
            {
                MoveIntoActionRange(target, action);
                _fface.Navigator.FaceHeading(target.Position);
                Player.SetTarget(_fface, target);

                _fface.Navigator.Reset();
                TimeWaiter.Pause(100);

                if (ResourceHelper.IsSpell(action.AbilityType))
                {
                    CastSpell(action);
                }
                else
                {
                    CastAbility(action);
                }

                action.Usages++;
                action.LastCast = DateTime.Now.AddSeconds(action.Recast);

                TimeWaiter.Pause(Config.Instance.GlobalCooldown);
            }
        }

        private void MoveIntoActionRange(IUnit target, BattleAbility action)
        {
            if (target.Distance > action.Distance)
            {
                _fface.Navigator.DistanceTolerance = action.Distance;
                _fface.Navigator.GotoNPC(target.Id, Config.Instance.IsObjectAvoidanceEnabled);
            }
        }        

        private bool CastAbility(BattleAbility ability)
        {
            _fface.Windower.SendString(ability.Command);
            TimeWaiter.Pause(100);
            return true;
        }

        /// <summary>
        /// Casts a spell, repeating the command until the cast bar starts to fill.
        /// </summary>
        /// <returns>True when the cast completed.</returns>
        private bool CastSpell(BattleAbility ability)
        {
            var castMonitor = new CastMonitor(() => _fface.Player.CastPercentEx);
            var deadline = DateTime.Now.AddSeconds(3);

            while (DateTime.Now < deadline)
            {
                while (Player.Instance.IsMoving && DateTime.Now < deadline)
                {
                    Player.StopRunning(_fface);
                }

                if (_fface.Player.Status == Status.Healing)
                {
                    Player.Stand(_fface);
                }

                // Chainspell casts are instant and never show on the cast bar.
                if (_fface.Player.StatusEffects.Contains(StatusEffect.Chainspell))
                {
                    _fface.Windower.SendString(ability.Command);
                    TimeWaiter.Pause(2000);
                    return true;
                }

                var previous = _fface.Player.CastPercentEx;
                _fface.Windower.SendString(ability.Command);
                if (castMonitor.WaitForStart(previous, TimeSpan.FromMilliseconds(500))) return castMonitor.WaitForEnd();
            }

            return false;
        }
    }
}
