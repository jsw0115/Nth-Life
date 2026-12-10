using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Save
{
    /// <summary>
    /// 판 저장의 섹션 하나예요 (구현계획_저장 S14, 결정 357·382). 시스템 하나의 상태를 <see cref="LifeData"/>의
    /// 칸 하나에 담고(<see cref="Capture"/>) 되살려요(<see cref="Restore"/>). 구현은 <c>LifeSectionKinds.cs</c>(Core)에 있어요.
    /// </summary>
    public interface ILifeSection
    {
        /// <summary>되살리기에 실패했을 때 알려 줄 이름이에요.</summary>
        string Name { get; }

        /// <summary>지금 상태를 <paramref name="life"/>의 칸에 담아요.</summary>
        void Capture(LifeData life);

        /// <summary>칸의 값으로 상태를 되살려요. 모르는 id 같은 것은 예외로 알려요.</summary>
        void Restore(LifeData life);
    }

    /// <summary>
    /// 섹션을 등록한 차례대로 담고 되살려요 (S14: 앞 섹션의 값을 뒤 섹션이 써서 담기·되살리기가 같은 차례예요).
    /// 되살리다가 한 섹션이라도 실패하면 이름을 돌려줘서 컨트롤러가 판만 버려요 (S9).
    /// </summary>
    public sealed class LifeSections
    {
        private readonly List<ILifeSection> _sections = new List<ILifeSection>();

        /// <summary>등록한 섹션 수예요.</summary>
        public int Count => _sections.Count;

        /// <summary>등록한 차례대로의 섹션 이름이에요 (S14 차례를 확인할 때 써요).</summary>
        public IReadOnlyList<string> Names => _sections.ConvertAll(section => section.Name);

        /// <summary>섹션을 맨 뒤에 등록해요.</summary>
        public void Add(ILifeSection section)
        {
            _sections.Add(section ?? throw new ArgumentNullException(nameof(section)));
        }

        /// <summary>등록 차례대로 모두 담고, 끝에 <c>in_progress = true</c>로 해요 (S10).</summary>
        public void CaptureAll(LifeData life)
        {
            foreach (ILifeSection section in _sections)
            {
                section.Capture(life);
            }

            life.in_progress = true;
        }

        /// <summary>
        /// 등록 차례대로 되살려요. 모두 되살렸으면 null, 실패하면 그 섹션의 <see cref="ILifeSection.Name"/>이에요.
        /// 데이터가 어긋났을 때 나는 예외(인자·상태·키·범위)만 잡고, 나머지는 버그라서 그대로 던져요.
        /// </summary>
        public string RestoreAll(LifeData life)
        {
            foreach (ILifeSection section in _sections)
            {
                if (!TryRestore(section, life))
                {
                    return section.Name;
                }
            }

            return null;
        }

        /// <summary>판 칸을 새 기본값으로 비워요 (S10). 예전 칸(<c>age</c> 등)도 기본값이 돼요.</summary>
        public static void Clear(LifeData life)
        {
            life.Reset();
        }

        private static bool TryRestore(ILifeSection section, LifeData life)
        {
            try
            {
                section.Restore(life);
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException
                || e is KeyNotFoundException || e is IndexOutOfRangeException)
            {
                return false;
            }
        }
    }
}
