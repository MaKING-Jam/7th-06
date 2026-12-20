namespace MakingJam.Player
{
    // 홈 화면 히든 루트의 박수 세기. 키를 누른 순간마다 한 번씩만 센다(꾹 누르기는 호출하는 쪽에서 GetKeyDown으로 걸러짐).
    // 마지막 박수 뒤 timeout 동안 다음 박수가 없으면 0부터 다시 센다.
    public sealed class HomeClapCounter
    {
        readonly int goal;
        readonly float timeout;
        float lastClap;

        public int Count { get; private set; }
        public bool Reached => Count >= goal;

        public HomeClapCounter(int goal, float timeout)
        {
            this.goal = goal;
            this.timeout = timeout;
        }

        // 반환값: 이번 박수로 목표 횟수에 닿았으면 true (한 번만)
        public bool Clap(float now)
        {
            if (Reached) return false;
            Tick(now);
            Count++;
            lastClap = now;
            return Reached;
        }

        public void Tick(float now)
        {
            if (Count > 0 && !Reached && now - lastClap > timeout) Count = 0;
        }

        public void Reset() => Count = 0;
    }
}
