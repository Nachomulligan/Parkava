using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HealthSystem
{
    public class Health : IHealth
    {
        public int MaxHP { get; private set; }
        private int _hp;
        public event Action OnDeath = delegate { };
        public event Action<int, int, int> OnHealthChanged = delegate { };

        public Health(int maxHp)
        {
            MaxHP = maxHp;
            _hp = maxHp;
        }

        /// <summary>
        /// reduces health by the specified damage, clamping it andd triggers death if 0
        /// </summary>
        /// <param name="damagePoints"></param>
        public void TakeDamage(int damagePoints)
        {
            if (damagePoints < 0) return;
            int previousHealth = _hp;
            _hp = Mathf.Clamp(_hp - damagePoints, 0, MaxHP);
            if (_hp != previousHealth)
                OnHealthChanged(previousHealth, _hp, MaxHP);

            if (_hp <= 0) OnDeath?.Invoke();
        }

        /// <summary>
        /// restores health points up to the maximum health
        /// </summary>
        /// <param name="healPoints"></param>
        public void Heal(int healPoints)
        {
            if (healPoints < 0) return;
            int previousHealth = _hp;
            _hp = Mathf.Min(_hp + healPoints, MaxHP);
            if (_hp != previousHealth)
                OnHealthChanged(previousHealth, _hp, MaxHP);
        }

        public int GetCurrentHealth() => _hp;
        public int GetMaxHealth() => MaxHP;
    }
}
