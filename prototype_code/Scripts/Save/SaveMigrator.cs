using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Save
{
    /// <summary>
    /// 옛 세이브를 한 단계씩 지금 형식으로 바꿔요 (저장 설계 7장). 단계 하나는 "버전 n → n+1" 함수 하나예요.
    /// 지금 형식은 1이라 단계가 없어요. 형식을 바꿀 때 단계를 하나씩 더하고 테스트를 둬요.
    /// </summary>
    public sealed class SaveMigrator
    {
        private readonly IReadOnlyList<Action<SaveData>> _steps;

        /// <summary>단계 목록을 받아 만들어요. 첫 단계는 버전 1 → 2예요.</summary>
        public SaveMigrator(IReadOnlyList<Action<SaveData>> steps = null)
        {
            _steps = steps ?? Array.Empty<Action<SaveData>>();
        }

        /// <summary>지금 앱이 쓰는 세이브 형식 번호.</summary>
        public int CurrentVersion => _steps.Count + 1;

        /// <summary>세이브를 지금 형식까지 바꿔요. 단계마다 save_version을 1씩 올려요.</summary>
        public void Migrate(SaveData data)
        {
            while (data.header.save_version < CurrentVersion)
            {
                _steps[data.header.save_version - 1](data);
                data.header.save_version++;
            }
        }
    }
}
