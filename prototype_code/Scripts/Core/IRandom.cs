namespace NthLife.Core
{
    /// <summary>
    /// 무작위 수예요. 테스트에서는 정해진 값을 돌려주는 가짜로 바꿔요 (결정 78).
    /// </summary>
    public interface IRandom
    {
        /// <summary>
        /// 0 이상 1 미만의 수를 돌려줘요.
        /// </summary>
        double NextDouble();

        /// <summary>
        /// 0 이상 maxExclusive 미만의 정수를 돌려줘요.
        /// </summary>
        int Next(int maxExclusive);
    }
}
