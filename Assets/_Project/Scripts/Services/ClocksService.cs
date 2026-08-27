using System;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Services
{
    public class ClocksService
    {
        readonly SaveService _save;
        public event Action OnChanged;

        public int Clocks => _save.Data.clocks;

        public ClocksService(SaveService save)
        {
            _save = save;
        }

        public bool TrySpend(int amount = 1)
        {
            if (_save.Data.clocks < amount)
                return false;

            _save.Data.clocks -= amount;
            _save.Save();
            OnChanged?.Invoke();
            return true;
        }

        public void Add(int amount)
        {
            _save.Data.clocks = Mathf.Max(0, _save.Data.clocks + amount);
            _save.Save();
            OnChanged?.Invoke();
        }

        public bool TryClaimDaily(int bonusAmount = 5)
        {
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (_save.Data.lastDailyClaimDate == today)
                return false;

            _save.Data.lastDailyClaimDate = today;
            Add(bonusAmount);
            return true;
        }

        public bool IsDailyAvailable()
        {
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return _save.Data.lastDailyClaimDate != today;
        }
    }
}
